using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using RibbonKit.Animation;
using RibbonKit.Controls;
using RibbonKit.Theming;
using Xunit;
using RibbonKeyTipService = RibbonKit.Controls.KeyTipService;

namespace RibbonKit.Tests;

public sealed class RibbonParityInteractionTests
{
    [Theory]
    [InlineData(RibbonSplitButtonLayout.Horizontal)]
    [InlineData(RibbonSplitButtonLayout.Vertical)]
    public void Split_primary_updates_binding_once_and_QAT_reflects_source_state(RibbonSplitButtonLayout layout) => Sta.Run(() =>
    {
        ThemeManager.Apply(Sta.UseApplication(), RibbonTheme.Office2024Flat);
        var state = new CheckBox { IsChecked = false };
        var split = new RibbonSplitButton { Header = "Guides", CheckOnClick = true, Layout = layout };
        var binding = new Binding(nameof(CheckBox.IsChecked)) { Source = state };
        split.SetBinding(RibbonSplitButton.IsCheckedProperty, binding);
        split.Items.Add(new RibbonMenuItem { Header = "Guide options" });
        var events = new List<string>();
        split.IsCheckedChanged += (_, _) => events.Add($"checked={split.IsChecked}");
        split.Click += (_, _) => events.Add("click");
        var command = new RoutedCommand();
        split.Command = command;
        var ribbon = new Ribbon { QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon };
        ribbon.Tabs.Add(Tab("View", split));
        var window = WindowFor(ribbon);
        window.CommandBindings.Add(new CommandBinding(command, (_, _) => events.Add("command")));
        window.Resources["RibbonKit.Brushes.Control.CheckedBackground"] = Brushes.Magenta;
        try
        {
            window.Show(); Layout(window);
            Assert.True(ribbon.AddToQuickAccess(split));
            Layout(window);
            var copy = Assert.IsType<RibbonSplitButton>(Assert.Single(ribbon.QuickAccessItems));
            var primary = Part<Button>(split, "PART_Primary");
            var sourceArrow = Part<ToggleButton>(split, "PART_Toggle");
            var sourceArrowChrome = Part<Border>(sourceArrow, "Chrome");
            Assert.Equal(layout == RibbonSplitButtonLayout.Vertical ? 1 : 0, Grid.GetRow(sourceArrow));
            RibbonKeyTipService.InvokeControl(primary);
            Layout(window);
            Assert.Equal(new[] { "checked=True", "click", "command" }, events);
            Assert.True(state.IsChecked);
            Assert.True(copy.IsChecked);
            Assert.Same(Brushes.Magenta, Part<Border>(primary, "Chrome").Background);
            var checkedBorder = split.FindResource("RibbonKit.Brushes.Control.CheckedBorder");
            Assert.Same(checkedBorder, sourceArrowChrome.BorderBrush);
            Assert.Equal(new Thickness(1), sourceArrowChrome.BorderThickness);
            Assert.Equal(Colors.Transparent, Assert.IsType<SolidColorBrush>(sourceArrowChrome.Background).Color);

            events.Clear();
            var arrow = Part<ToggleButton>(copy, "PART_Toggle");
            var arrowChrome = Part<Border>(arrow, "Chrome");
            Assert.Same(checkedBorder, arrowChrome.BorderBrush);
            RibbonKeyTipService.InvokeControl(arrow);
            Layout(window);
            Assert.True(copy.IsDropDownOpen);
            Assert.True(split.IsChecked);
            Assert.Empty(events);
            Assert.Same(Brushes.Magenta, Part<Border>(Part<Button>(copy, "PART_Primary"), "Chrome").Background);
            Assert.Same(copy.FindResource("RibbonKit.Brushes.Control.PressedBorder"), arrowChrome.BorderBrush);
            copy.IsDropDownOpen = false;
            Layout(window);
            Assert.Same(checkedBorder, arrowChrome.BorderBrush);

            var peer = UIElementAutomationPeer.CreatePeerForElement(copy);
            Assert.IsAssignableFrom<IInvokeProvider>(peer.GetPattern(PatternInterface.Invoke)).Invoke();
            Assert.Equal(new[] { "checked=False", "click", "command" }, events);
            Assert.False(state.IsChecked);
            Assert.False(copy.IsChecked);

            events.Clear();
            state.IsChecked = true;
            Assert.True(copy.IsChecked);
            Assert.Equal(new[] { "checked=True" }, events);
            events.Clear();
            split.CheckOnClick = false;
            RibbonKeyTipService.InvokeControl(split);
            Assert.True(split.IsChecked);
            Assert.Equal(new[] { "click", "command" }, events);
            Assert.Same(binding, BindingOperations.GetBinding(split, RibbonSplitButton.IsCheckedProperty));
        }
        finally { window.Close(); Sta.ResetApplication(); }
    });

    [Theory]
    [InlineData(RibbonTheme.Office2010, FlowDirection.LeftToRight, RibbonLayoutMode.Classic)]
    [InlineData(RibbonTheme.Office2024, FlowDirection.RightToLeft, RibbonLayoutMode.Simplified)]
    public void A_single_tab_press_opens_the_live_body_without_expanding_layout(
        RibbonTheme theme, FlowDirection flow, RibbonLayoutMode layoutMode) => Sta.Run(() =>
    {
        ThemeManager.Apply(Sta.UseApplication(), theme);
        var animation = RibbonAnimation.GlobalLevel;
        var editor = new RibbonTextBox { Header = "Title", Text = "Original" };
        var command = new RibbonSplitButton { Header = "Insert object", CheckOnClick = true };
        command.Items.Add(new RibbonMenuItem { Header = "Insert link" });
        var home = Tab("Home", editor);
        var insert = Tab("Insert", command);
        var ribbon = new Ribbon { IsMinimized = true, FlowDirection = flow, LayoutMode = layoutMode,
            QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon };
        ribbon.Tabs.Add(home);
        ribbon.Tabs.Add(insert);
        var document = new TextBox { Text = "Document" };
        var panel = new DockPanel();
        DockPanel.SetDock(ribbon, Dock.Top);
        panel.Children.Add(ribbon);
        panel.Children.Add(document);
        var window = WindowFor(panel);
        try
        {
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            window.Show(); Layout(window);
            var tabs = Part<RibbonTabControl>(ribbon, "TabControlHost");
            var popup = Part<Popup>(tabs, "PART_MinimizedBodyPopup");
            var body = Part<Grid>(tabs, "ContentPresentationHost");
            var dock = Part<Decorator>(tabs, "PART_DockedBody");
            double minimizedHeight = ribbon.ActualHeight;
            Assert.False(popup.IsOpen);

            Press(home); // The already-selected tab raises no SelectionChanged event.
            Assert.True(popup.IsOpen);
            Assert.Same(ribbon, popup.PlacementTarget);
            Assert.True(ribbon.IsMinimized);
            Assert.Equal(minimizedHeight, ribbon.ActualHeight);
            Assert.True(body.IsVisible);
            Assert.Null(dock.Child);
            Assert.Same(body, Assert.IsAssignableFrom<Decorator>(popup.Child).Child);
            if (layoutMode == RibbonLayoutMode.Classic) Assert.True(editor.IsVisible);
            editor.Text = "Edited";

            document.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, Environment.TickCount, home, document)
                { RoutedEvent = Keyboard.GotKeyboardFocusEvent });
            Layout(window);
            Assert.False(popup.IsOpen);
            Assert.Same(body, dock.Child);
            Assert.False(body.IsVisible);

            Press(insert);
            Assert.True(popup.IsOpen);
            Assert.Same(insert, ribbon.SelectedTab);
            if (layoutMode == RibbonLayoutMode.Classic)
            {
                RibbonKeyTipService.InvokeControl(Part<ToggleButton>(command, "PART_Toggle"));
                Layout(window);
                Assert.True(command.IsDropDownOpen);
                Assert.True(popup.IsOpen);
                PressKey(body, Key.Escape);
                Assert.False(command.IsDropDownOpen);
                Assert.True(popup.IsOpen);
            }
            PressKey(body, Key.Escape);
            Assert.False(popup.IsOpen);

            Press(insert);
            Assert.True(popup.IsOpen);
            Press(document);
            Assert.False(popup.IsOpen);

            if (layoutMode == RibbonLayoutMode.Classic)
            {
                Press(insert);
                var primary = Part<Button>(command, "PART_Primary");
                RibbonKeyTipService.InvokeControl(primary);
                Layout(window);
                Assert.True(command.IsChecked);
                Assert.True(popup.IsOpen);
                RibbonKeyTipService.InvokeControl(primary);
                Layout(window);
                Assert.False(command.IsChecked);
                Assert.True(popup.IsOpen);
                command.CheckOnClick = false;
                RibbonKeyTipService.InvokeControl(primary);
                Layout(window);
                Assert.False(popup.IsOpen);
            }

            Press(home);
            Assert.True(popup.IsOpen);
            Assert.Equal("Edited", editor.Text);
            ribbon.IsMinimized = false;
            Layout(window);
            Assert.False(popup.IsOpen);
            Assert.True(body.IsVisible);
            Assert.Same(body, dock.Child);
            Assert.True(ribbon.ActualHeight > minimizedHeight);
        }
        finally { window.Close(); RibbonAnimation.GlobalLevel = animation; Sta.ResetApplication(); }

        void Press(UIElement target)
        {
            target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                { RoutedEvent = Mouse.PreviewMouseDownEvent });
            Layout(window);
        }

        void PressKey(UIElement source, Key key)
        {
            source.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(source), Environment.TickCount, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            Layout(window);
        }
    });

    [Fact]
    public void Toggle_primary_KeyTip_keeps_collapsed_group_and_minimized_body_open() => Sta.Run(() =>
    {
        ThemeManager.Apply(Sta.UseApplication(), RibbonTheme.Office2024);
        var previousMotion = RibbonAnimation.GlobalLevel;
        var ribbon = new Ribbon { IsMinimized = true };
        var split = new RibbonSplitButton { Header = "Guides", CheckOnClick = true, Width = 680 };
        RibbonKit.Controls.KeyTip.SetKeys(split, "P");
        var tab = Tab("Home", split);
        RibbonKit.Controls.KeyTip.SetKeys(tab, "H");
        var group = Assert.Single(tab.Groups);
        group.ReductionMode = RibbonGroupReductionMode.Collapse;
        RibbonKit.Controls.KeyTip.SetKeys(group, "G");
        tab.Groups.Add(new RibbonGroup { Header = "Fixed commands", CanResize = false, Width = 600 });
        ribbon.Tabs.Add(tab);
        var window = WindowFor(ribbon);
        try
        {
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            window.Show(); Layout(window);
            PressKey(Key.F10);
            PressKey(Key.H);
            var popup = Part<Popup>(Part<RibbonTabControl>(ribbon, "TabControlHost"), "PART_MinimizedBodyPopup");
            Assert.True(popup.IsOpen);
            Assert.Equal(RibbonGroupSizeState.Collapsed, group.SizeState);
            PressKey(Key.G);
            var groupPopup = Part<Popup>(group, "PART_Popup");
            Assert.True(groupPopup.IsOpen);
            PressKey(Key.P);
            Assert.True(split.IsChecked);
            Assert.True(groupPopup.IsOpen);
            Assert.True(popup.IsOpen);
        }
        finally { window.Close(); RibbonAnimation.GlobalLevel = previousMotion; Sta.ResetApplication(); }

        void PressKey(Key key)
        {
            window.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window),
                Environment.TickCount, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent });
            Layout(window);
        }
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Toggle_primary_keeps_overflow_open_for_repeated_activation(bool simplified) => Sta.Run(() =>
    {
        ThemeManager.Apply(Sta.UseApplication(), RibbonTheme.Office2024);
        var previousMotion = RibbonAnimation.GlobalLevel;
        var split = new RibbonSplitButton { Header = "Guides", CheckOnClick = true, Icon = new DrawingImage() };
        split.Items.Add(new RibbonMenuItem { Header = "Guide options" });
        var tab = Tab("View", split);
        var ribbon = new Ribbon { QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon };
        ribbon.Tabs.Add(tab);
        if (simplified)
        {
            Ribbon.SetSimplifiedPlacement(split, RibbonSimplifiedPlacement.Inline);
            ribbon.LayoutMode = RibbonLayoutMode.Simplified;
        }
        else
        {
            for (int i = 0; i < 3; i++)
                ribbon.QuickAccessItems.Add(new RibbonButton { Header = "Save", Icon = new DrawingImage() });
            Assert.True(ribbon.AddToQuickAccess(split));
        }

        int clicks = 0;
        split.Click += (_, _) => clicks++;
        var window = WindowFor(ribbon);
        try
        {
            RibbonAnimation.GlobalLevel = RibbonAnimationLevel.None;
            window.Show(); Layout(window);
            var toolbar = simplified ? ((RibbonGroupsHost)tab.Content).SimplifiedToolBar! : ribbon.ActiveQuickAccessToolBar!;
            toolbar.Width = 40; Layout(window);
            Assert.True(toolbar.HasOverflow);
            toolbar.OpenOverflow(); Layout(window);
            var popup = Part<Popup>(toolbar, "PART_OverflowPopup");
            var entry = Assert.Single(toolbar.OverflowEntries.OfType<RibbonSplitButton>());
            foreach (bool state in new[] { true, false })
            {
                ButtonCommandInvocation.RaiseClickAndExecute(entry.PrimaryPart!); Layout(window);
                Assert.Equal(state, split.IsChecked);
                Assert.Equal(state, entry.IsChecked);
                Assert.True(popup.IsOpen);
            }
            Assert.Equal(2, clicks);

            split.CheckOnClick = false;
            ButtonCommandInvocation.RaiseClickAndExecute(entry.PrimaryPart!); Layout(window);
            Assert.False(split.IsChecked);
            Assert.Equal(3, clicks);
            Assert.False(popup.IsOpen);
        }
        finally { window.Close(); RibbonAnimation.GlobalLevel = previousMotion; Sta.ResetApplication(); }
    });

    [Fact]
    public void Minimized_body_animates_both_ways_and_can_reopen_during_dismissal() => Sta.Run(() =>
    {
        ThemeManager.Apply(Sta.UseApplication(), RibbonTheme.Office2024Flat);
        const RibbonAnimationAction action = RibbonAnimationAction.RibbonMinimize;
        var previousMotion = RibbonAnimation.GetActionOverride(action);
        bool previousReduceMotion = RibbonAnimation.RespectSystemReduceMotion;
        var ribbon = new Ribbon { IsMinimized = true };
        var tab = Tab("View", new RibbonTextBox { Header = "Title", Text = "Draft" });
        ribbon.Tabs.Add(tab);
        var document = new TextBox();
        DockPanel.SetDock(ribbon, Dock.Top);
        var window = WindowFor(new DockPanel { Children = { ribbon, document } });
        try
        {
            RibbonAnimation.RespectSystemReduceMotion = false;
            RibbonAnimation.SetActionLevel(action, RibbonAnimationLevel.Expressive);
            window.Show(); Layout(window);
            var tabs = Part<RibbonTabControl>(ribbon, "TabControlHost");
            var popup = Part<Popup>(tabs, "PART_MinimizedBodyPopup");
            var body = Part<Grid>(tabs, "ContentPresentationHost");
            var dock = Part<Decorator>(tabs, "PART_DockedBody");
            double minimizedHeight = ribbon.ActualHeight;

            Assert.True(ribbon.OpenMinimizedTabBody(tab));
            Assert.True(popup.IsOpen);
            Assert.True(body.HasAnimatedProperties);
            Assert.True(Assert.IsType<TranslateTransform>(body.RenderTransform).Y < 0d);
            FinishMotion(() => !body.HasAnimatedProperties);
            Assert.Equal(1d, body.Opacity);
            Assert.Equal(minimizedHeight, ribbon.ActualHeight);

            PressDocument();
            Assert.True(popup.IsOpen);
            Assert.True(body.HasAnimatedProperties);
            Assert.False(popup.IsHitTestVisible);
            Assert.Null(dock.Child);
            Assert.True(ribbon.OpenMinimizedTabBody(tab));
            FinishMotion(() => !body.HasAnimatedProperties);
            Assert.True(popup.IsOpen);
            Assert.True(popup.IsHitTestVisible);
            Assert.Equal(1d, body.Opacity);

            PressDocument();
            FinishMotion(() => !popup.IsOpen);
            Assert.Same(body, dock.Child);
            Assert.Equal(Visibility.Collapsed, body.Visibility);
            Assert.Equal(1d, body.Opacity);
            Assert.True(body.RenderTransform.Value.IsIdentity);
            Assert.Equal(minimizedHeight, ribbon.ActualHeight);

            Assert.True(ribbon.OpenMinimizedTabBody(tab));
            PressDocument();
            ribbon.IsMinimized = false;
            Assert.False(popup.IsOpen);
            Assert.Same(body, dock.Child);
            FinishMotion(() => !body.HasAnimatedProperties);
            Assert.True(body.IsVisible);
        }
        finally
        {
            window.Close();
            if (previousMotion is { } level) RibbonAnimation.SetActionLevel(action, level);
            else RibbonAnimation.ClearActionLevel(action);
            RibbonAnimation.RespectSystemReduceMotion = previousReduceMotion;
            Sta.ResetApplication();
        }

        void PressDocument() => document.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,
            Environment.TickCount, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent });
    });

    private static void FinishMotion(Func<bool> finished)
    {
        var frame = new DispatcherFrame();
        long deadline = Environment.TickCount64 + 4000;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
        timer.Tick += (_, _) => frame.Continue = !finished() && Environment.TickCount64 < deadline;
        timer.Start();
        try { Dispatcher.PushFrame(frame); }
        finally { timer.Stop(); }
        Assert.True(finished(), "The ribbon body transition did not finish.");
    }

    private static RibbonTab Tab(string header, Control command)
    {
        var group = new RibbonGroup { Header = "Commands" };
        group.Items.Add(command);
        var tab = new RibbonTab { Header = header };
        tab.Groups.Add(group);
        return tab;
    }

    private static Window WindowFor(UIElement content) => new()
    {
        Content = content, Width = 900, Height = 410,
        Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false,
    };

    private static T Part<T>(Control control, string name) => Assert.IsAssignableFrom<T>(control.Template.FindName(name, control));

    private static void Layout(Window window) { Sta.Drain(); window.UpdateLayout(); Sta.Drain(); }
}
