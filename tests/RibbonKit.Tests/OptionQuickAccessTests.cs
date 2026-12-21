using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using RibbonKit.Controls;
using RibbonKit.Theming;
using Xunit;
using RibbonKeyTipService = RibbonKit.Controls.KeyTipService;

namespace RibbonKit.Tests;

public sealed class OptionQuickAccessTests
{
    [Fact]
    public void Checkbox_copies_use_native_three_state_activation_and_live_presentation() => Sta.Run(() =>
    {
        var state = new CheckBox { IsChecked = false };
        var source = new RibbonCheckBox { Content = "Show guides", IsThreeState = true };
        var binding = new Binding(nameof(CheckBox.IsChecked)) { Source = state, Mode = BindingMode.TwoWay };
        source.SetBinding(ToggleButton.IsCheckedProperty, binding);
        var ribbon = CreateRibbon(source);
        Assert.True(ribbon.AddToQuickAccess(source));
        Assert.False(ribbon.AddToQuickAccess(source));
        var strip = Assert.IsType<RibbonOptionQuickAccessProxy>(Assert.Single(ribbon.QuickAccessItems));
        var copy = Assert.IsType<RibbonOptionQuickAccessProxy>(ribbon.CreateCommandProxy(source, RibbonControlSize.Large));
        Assert.Equal("Show guides", strip.Header);
        Assert.Equal("Show guides", strip.ScreenTipTitle);
        var large = new DrawingImage();
        source.LargeIcon = large;
        Assert.Same(large, strip.Icon);
        Assert.Same(large, copy.LargeIcon);
        var icon = new DrawingImage();
        source.Icon = icon;
        Assert.Same(icon, strip.Icon);
        Assert.Same(large, copy.LargeIcon);

        var events = new List<string>();
        source.Checked += (_, _) => events.Add("checked");
        source.Indeterminate += (_, _) => events.Add("mixed");
        source.Unchecked += (_, _) => events.Add("unchecked");
        source.Click += (_, _) => events.Add("click");
        source.Command = new CallbackCommand(() => events.Add("command"));
        strip.Click += (_, _) => events.Add("copy click");
        var peer = UIElementAutomationPeer.CreatePeerForElement(strip);
        var toggle = Assert.IsAssignableFrom<IToggleProvider>(peer.GetPattern(PatternInterface.Toggle));
        toggle.Toggle();
        Assert.True(state.IsChecked);
        Assert.True(copy.IsChecked);
        RibbonKeyTipService.InvokeControl(copy);
        Assert.Null(state.IsChecked);
        Assert.Null(strip.IsChecked);
        Assert.Equal(ToggleState.Indeterminate, toggle.ToggleState);
        RibbonKeyTipService.InvokeControl(strip);
        Assert.False(state.IsChecked);
        Assert.False(copy.IsChecked);
        Assert.Same(binding, BindingOperations.GetBinding(source, ToggleButton.IsCheckedProperty));
        Assert.Equal(new[] { "checked", "click", "command", "mixed", "click", "command", "unchecked", "click", "command" }, events);

        state.IsChecked = true;
        Assert.True(strip.IsChecked);
        Assert.True(copy.IsChecked);
        Assert.Equal(3, events.Count(entry => entry == "click"));
        source.IsEnabled = false;
        Assert.False(strip.IsEnabled);
        RibbonKeyTipService.InvokeControl(strip);
        Assert.True(source.IsChecked);
        Assert.Equal(3, events.Count(entry => entry == "command"));
    });

    [Theory]
    [InlineData("")]
    [InlineData("QatSpacing")]
    public void Copied_radios_select_the_original_group_and_serialize_with_stable_ids(string groupName) => Sta.Run(() =>
    {
        var first = new RibbonRadioButton { Header = "Compact", GroupName = groupName, IsChecked = true };
        var second = new RibbonRadioButton { Header = "Comfortable", GroupName = groupName };
        var panel = new StackPanel { Children = { first, second } };
        var command = new RibbonButton { Header = "Save" };
        var ribbon = CreateRibbon(command);
        ribbon.AddToQuickAccess(command);
        string legacyId = RibbonCustomizationSerializer.CaptureLayout(ribbon).QuickAccess.Single().Ref!;
        ribbon.Tabs[1].Groups[0].Items.Insert(0, panel);
        Assert.True(ribbon.AddToQuickAccess(second));
        var radio = Assert.IsType<RibbonOptionQuickAccessProxy>(ribbon.QuickAccessItems[1]);
        var peer = UIElementAutomationPeer.CreatePeerForElement(radio);
        Assert.Equal(AutomationControlType.RadioButton, peer.GetAutomationControlType());
        Assert.Null(peer.GetPattern(PatternInterface.Toggle));
        var selection = Assert.IsAssignableFrom<ISelectionItemProvider>(peer.GetPattern(PatternInterface.SelectionItem));
        selection.Select();
        Assert.False(first.IsChecked);
        Assert.True(second.IsChecked);
        Assert.True(selection.IsSelected);
        RibbonKeyTipService.InvokeControl(radio);
        Assert.True(second.IsChecked);
        Assert.Same(ribbon.Tabs[0], ribbon.SelectedTab);

        string json = RibbonCustomizationSerializer.Serialize(ribbon);
        var refs = RibbonCustomizationSerializer.CaptureLayout(ribbon).QuickAccess.Select(item => item.Ref).ToArray();
        Assert.Equal(legacyId, refs[0]);
        Assert.StartsWith("auto:option:", refs[1]);
        ribbon.QuickAccessItems.Clear();
        RibbonCustomizationSerializer.Apply(ribbon, json);
        Assert.Same(second, Ribbon.GetQuickAccessSource(Assert.IsType<RibbonOptionQuickAccessProxy>(ribbon.QuickAccessItems[1])));
        panel.Children.Remove(second);
        RibbonCustomizationSerializer.Apply(ribbon, json);
        Assert.Same(command, Ribbon.GetQuickAccessSource(Assert.IsType<RibbonButton>(Assert.Single(ribbon.QuickAccessItems))));
    });

    [Fact]
    public void Option_overflow_shows_mixed_state_and_stays_open_on_activation() => Sta.Run(() =>
    {
        var app = Sta.UseApplication();
        ThemeManager.Apply(app, RibbonTheme.Office2024);
        var source = new RibbonCheckBox { Header = "Mixed option", IsThreeState = true, IsChecked = null };
        var ribbon = CreateRibbon(source);
        ribbon.QuickAccessPosition = RibbonQuickAccessPosition.TabRow;
        ribbon.QuickAccessMaxWidth = 65;
        for (int index = 0; index < 4; index++)
            ribbon.QuickAccessItems.Add(new RibbonButton { Header = "Button", Size = RibbonControlSize.Small });
        Assert.True(ribbon.AddToQuickAccess(source));
        var window = new Window { Content = ribbon, Width = 920, Height = 400, Left = -10000,
            Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show(); Layout();
            var strip = Assert.IsType<RibbonOptionQuickAccessProxy>(ribbon.QuickAccessItems[^1]);
            strip.ApplyTemplate();
            var label = Assert.IsType<TextBlock>(strip.Template.FindName("SmallOptionLabel", strip));
            Assert.Equal(Visibility.Visible, label.Visibility);
            var tabs = Assert.IsType<RibbonTabControl>(ribbon.Template.FindName("TabControlHost", ribbon));
            var toolbar = Assert.IsType<RibbonQuickAccessToolBar>(tabs.Template.FindName("QatTabRowHost", tabs));
            Assert.True(toolbar.HasOverflow);
            toolbar.OpenOverflow(); Layout();
            var popup = Assert.IsType<Popup>(toolbar.Template.FindName("PART_OverflowPopup", toolbar));
            var entries = Assert.IsAssignableFrom<ItemsControl>(toolbar.Template.FindName("PART_OverflowHost", toolbar));
            var option = Assert.Single(entries.Items.OfType<RibbonOptionQuickAccessProxy>());
            var mark = Assert.IsAssignableFrom<FrameworkElement>(option.Template.FindName("MixedOptionMark", option));
            Assert.Equal(Visibility.Visible, mark.Visibility);
            Assert.True(RibbonKeyTipService.KeepsContainingSurfaceOpenAfterKeyTip(option));
            RibbonKeyTipService.InvokeControl(option); Layout();
            Assert.False(source.IsChecked);
            Assert.False(strip.IsChecked);
            Assert.Equal(Visibility.Collapsed, mark.Visibility);
            Assert.True(popup.IsOpen);
        }
        finally { window.Close(); Sta.ResetApplication(); }

        void Layout() { window.UpdateLayout(); Sta.Drain(); }
    });

    private static Ribbon CreateRibbon(FrameworkElement command)
    {
        var home = new RibbonTab { Header = "Home" };
        var options = new RibbonTab { Header = "View" };
        options.Groups.Add(new RibbonGroup { Header = "Options", Items = { command } });
        return new Ribbon { Tabs = { home, options }, SelectedTab = home };
    }

    private sealed class CallbackCommand(Action action) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => action();
    }
}
