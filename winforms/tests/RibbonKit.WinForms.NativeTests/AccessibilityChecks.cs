using System.Diagnostics;
using System.Windows.Automation;
using WF = System.Windows.Forms;

namespace RibbonKit.WinForms.NativeTests;

internal static partial class Program
{
    private static void AccessibilityServer()
    {
        WF.Application.SetHighDpiMode(WF.HighDpiMode.PerMonitorV2);
        WF.Application.EnableVisualStyles();
        using var form = new WF.Form { Text = "Ribbon accessibility", Width = 1100, Height = 380 };
        var ribbon = new RibbonControl { Name = "native.ribbon", AnimationLevel = RibbonAnimationLevel.None, QuickAccessVisible = true };
        var home = new RibbonTab { Id = "home", Text = "Home" };
        var group = new RibbonGroup { Text = "Commands", CanResize = false };
        var check = new RibbonCheckBoxItem { Id = "check", Text = "Option", AccessibleDescription = "Details", ThreeState = true };
        ribbon.QuickAccessItems.Add(new RibbonQuickAccessReference { Id = "copy", Source = check });
        var split = new RibbonSplitButtonItem { Id = "split", Text = "Split", CheckOnClick = true };
        split.Items.Add(new RibbonButtonItem { Id = "child", Text = "Child" });
        var gallery = new RibbonGalleryItem { Id = "gallery", Text = "Style", IsInRibbon = true };
        gallery.Items.Add(new RibbonGalleryTile { Id = "tile", Text = "Blue" });
        group.Items.AddRange(check, new RibbonRadioButtonItem { Id = "radio", Text = "Radio" }, split,
            new RibbonTextBoxItem { Id = "edit", Text = "Name" }, gallery);
        home.Groups.Add(group);
        ribbon.Tabs.Add(home);
        for (int i = 0; i < 24; i++) ribbon.Tabs.Add(new RibbonTab { Text = "Additional tab " + i });
        ribbon.FileMenu.Visible = true;
        ribbon.FileMenu.Id = "file";
        var open = new RibbonButtonItem { Id = "open", Text = "Open", AccessibleName = "Open a file" };
        open.Click += (_, _) => ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
        ribbon.FileMenu.Items.Add(open);
        using var info = new WF.TextBox { Name = "info.text", Text = "Document" };
        using var print = new WF.TextBox { Name = "print.text", Text = "Printer" };
        ribbon.Backstage.Items.AddRange(new RibbonBackstagePageItem { Id = "info", Text = "Info", Content = info },
            new RibbonBackstagePageItem { Id = "print", Text = "Print", Content = print });
        form.Controls.Add(ribbon);
        WF.Application.Run(form);
    }

    private static int AccessibilityChecks(AutomationElement root, Process process)
    {
        var check = Find(root, "check");
        Check(check.Current.ControlType == ControlType.CheckBox && check.Current.HelpText == "Details", "Checkbox role and help");
        var toggle = (TogglePattern)check.GetCurrentPattern(TogglePattern.Pattern);
        ((TogglePattern)Find(root, "copy").GetCurrentPattern(TogglePattern.Pattern)).Toggle();
        toggle.Toggle();
        Check(toggle.Current.ToggleState == ToggleState.Indeterminate, "QAT and source share the three-state value");
        var radio = (SelectionItemPattern)Find(root, "radio").GetCurrentPattern(SelectionItemPattern.Pattern);
        using var selected = new ManualResetEventSlim();
        AutomationEventHandler selectionHandler = (_, _) => selected.Set();
        var radioElement = Find(root, "radio");
        Automation.AddAutomationEventHandler(SelectionItemPattern.ElementSelectedEvent, radioElement, TreeScope.Element, selectionHandler);
        try
        {
            radio.Select();
            Check(selected.Wait(8000), "Selection event");
        }
        finally { Automation.RemoveAutomationEventHandler(SelectionItemPattern.ElementSelectedEvent, radioElement, selectionHandler); }
        Check(radio.Current.IsSelected, "Radio selection");
        var edit = (ValuePattern)Find(root, "edit").GetCurrentPattern(ValuePattern.Pattern);
        edit.SetValue("Test");
        Check(edit.Current.Value == "Test", "Value round trip");
        var tabs = (ScrollPattern)Find(root, "ribbon.tabs").GetCurrentPattern(ScrollPattern.Pattern);
        tabs.SetScrollPercent(100, ScrollPattern.NoScroll);
        Check(tabs.Current.HorizontalScrollPercent == 100, "Tab scroll percent");
        tabs.SetScrollPercent(0, ScrollPattern.NoScroll);
        var gallery = Find(root, "gallery");
        var tile = Find(gallery, "tile");
        ((SelectionItemPattern)tile.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        var selection = (SelectionPattern)gallery.GetCurrentPattern(SelectionPattern.Pattern);
        Check(selection.Current.GetSelection().Single().Current.AutomationId == "tile", "Gallery selection container");
        var split = Find(root, "split");
        ((InvokePattern)split.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        Check(((TogglePattern)split.GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState == ToggleState.On, "Split primary action");
        var menu = (ExpandCollapsePattern)split.GetCurrentPattern(ExpandCollapsePattern.Pattern);
        using var focus = new ManualResetEventSlim();
        var splitId = split.GetRuntimeId();
        AutomationFocusChangedEventHandler focusHandler = (sender, _) =>
        {
            if (sender is AutomationElement element && element.GetRuntimeId().SequenceEqual(splitId)) focus.Set();
        };
        check.SetFocus();
        Automation.AddAutomationFocusChangedEventHandler(focusHandler);
        try
        {
            split.SetFocus();
            Check(split.Current.HasKeyboardFocus, "Focused split command");
            Check(focus.Wait(8000), "Keyboard focus notification");
        }
        finally { Automation.RemoveAutomationFocusChangedEventHandler(focusHandler); }
        menu.Expand();
        AutomationElement? child = null;
        Wait(() => (child = AutomationElement.RootElement.FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ProcessIdProperty, process.Id),
            new PropertyCondition(AutomationElement.AutomationIdProperty, "child")))) is not null);
        Check(menu.Current.ExpandCollapseState == ExpandCollapseState.Expanded, "Split popup discovery");
        ((InvokePattern)child!.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        Wait(() => split.Current.HasKeyboardFocus);
        Check(menu.Current.ExpandCollapseState == ExpandCollapseState.Collapsed, "Split collapse and focus return");
        using var structure = new ManualResetEventSlim();
        StructureChangedEventHandler handler = (_, _) => structure.Set();
        Automation.AddStructureChangedEventHandler(root, TreeScope.Element, handler);
        try
        {
            var minimize = (TogglePattern)Find(root, "ribbon.minimize").GetCurrentPattern(TogglePattern.Pattern);
            minimize.Toggle();
            Check(structure.Wait(8000) && Find(root, "check", false) == null, "Minimize structure notification");
            minimize.Toggle();
        }
        finally { Automation.RemoveStructureChangedEventHandler(root, handler); }
        var file = (ExpandCollapsePattern)Find(root, "file").GetCurrentPattern(ExpandCollapsePattern.Pattern);
        file.Expand();
        AutomationElement? open = null;
        Wait(() => (open = AutomationElement.RootElement.FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ProcessIdProperty, process.Id),
            new PropertyCondition(AutomationElement.NameProperty, "Open a file")))) is not null);
        Check(open!.Current.IsEnabled, "Application menu accessible name and availability");
        ((InvokePattern)open.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        Wait(() => file.Current.ExpandCollapseState == ExpandCollapseState.Collapsed);
        file.Expand();
        var window = AutomationElement.FromHandle(process.MainWindowHandle);
        var navigation = Find(window, "ribbon.backstage.navigation");
        Check(Find(window, "ribbon.backstage.page").Current.Name == "Info", "Backstage active page");
        ((InvokePattern)Find(navigation, "print").GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        Wait(() => Find(window, "ribbon.backstage.page").Current.Name == "Print");
        Check(Find(window, "print.text").Current.IsEnabled, "Backstage native editor discovery after page change");
        file.Collapse();
        return 0;
    }
}
