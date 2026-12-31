using System.Text.Json;

namespace RibbonKit.WinForms.Showcase;

public partial class MainForm
{
    internal static void CheckBackdropPreferencesHidden(string directory)
    {
        Directory.CreateDirectory(directory);
        string settings = Path.Combine(directory, "isolated-preferences"), path = Path.Combine(settings, "preferences.json");
        if (File.Exists(path)) throw new InvalidOperationException("Use a fresh diagnostic directory; existing preferences are preserved.");
        using var writer = new MainForm(settings);
        _ = writer.Handle; writer.OnLoad(EventArgs.Empty); // Execute the real startup/save lifecycle without Show/Application.Run.
        foreach (var material in new[] { RibbonWindowBackdrop.Mica, RibbonWindowBackdrop.Acrylic, RibbonWindowBackdrop.None })
        {
            writer.Backdrop = material; writer.ribbon.Backstage.NavigationBackgroundOpacity = 0;
            var saved = Persistence.ShowcasePreferences.FromJson(File.ReadAllText(path));
            if (saved.Backdrop != material || !saved.TransparentBackstage) throw new InvalidOperationException("Backdrop change did not automatically save requested appearance.");
        }
        writer.Backdrop = RibbonWindowBackdrop.Mica;
        writer._sampleAppearance.SelectTheme(RibbonBuiltInTheme.Office2010Blue);
        foreach (var frame in new[] { RibbonWindowFrameAppearance.Office2010Aero, RibbonWindowFrameAppearance.Standard, RibbonWindowFrameAppearance.Office2010Aero })
        {
            writer.FrameAppearance = frame;
            if (Persistence.ShowcasePreferences.FromJson(File.ReadAllText(path)).FrameAppearance != frame)
                throw new InvalidOperationException("Frame preference did not save immediately.");
        }
        foreach (var mode in new[] { RibbonFileMenuMode.Backstage, RibbonFileMenuMode.CommandMenu, RibbonFileMenuMode.Backstage })
        {
            writer.ribbon.FileMenuMode = mode;
            if (Persistence.ShowcasePreferences.FromJson(File.ReadAllText(path)).FileMenuMode != mode)
                throw new InvalidOperationException("File surface preference did not save immediately.");
        }
        var writerToggle = SquareNavigationToggle(writer);
        writerToggle.PerformClick();
        if (!Persistence.ShowcasePreferences.FromJson(File.ReadAllText(path)).SquareBackstageItems)
            throw new InvalidOperationException("Square Backstage toggle did not save immediately.");
        using var reader = new MainForm(settings);
        if (reader.Backdrop != RibbonWindowBackdrop.Mica || reader.ribbon.Backstage.NavigationBackgroundOpacity != 0)
            throw new InvalidOperationException("Actual Showcase startup did not restore backdrop/clear navigation preferences.");
        if (reader.FrameAppearance != RibbonWindowFrameAppearance.Office2010Aero || reader.ribbon.FileMenuMode != RibbonFileMenuMode.Backstage)
            throw new InvalidOperationException("Actual Showcase startup did not restore Aero/File surface preferences.");
        if (reader.ribbon.Backstage.NavigationItemLayout != RibbonBackstageNavigationItemLayout.IconAboveText || !SquareNavigationToggle(reader).Checked)
            throw new InvalidOperationException("Actual Showcase startup did not restore square Backstage items and the checked toggle.");
        reader._sampleAppearance.SelectTheme(RibbonBuiltInTheme.Office2024Light);
        if (reader.FrameAppearance != RibbonWindowFrameAppearance.Office2010Aero)
            throw new InvalidOperationException("Changing theme discarded the saved Aero preference.");
        writerToggle.PerformClick();
        if (Persistence.ShowcasePreferences.FromJson(File.ReadAllText(path)).SquareBackstageItems)
            throw new InvalidOperationException("Switching back to rows did not save immediately.");
        using var rows = new MainForm(settings);
        if (rows.ribbon.Backstage.NavigationItemLayout != RibbonBackstageNavigationItemLayout.Row || SquareNavigationToggle(rows).Checked)
            throw new InvalidOperationException("Actual Showcase startup did not restore rows and the unchecked toggle.");
        if (writer.Visible || reader.Visible || rows.Visible) throw new InvalidOperationException("Preference check unexpectedly showed a window.");
        File.WriteAllText(Path.Combine(directory, "result.log"), "PASS: automatic backdrop, Aero/Standard, File surface and square/row Backstage saves and startup restore; transparent navigation is zero-opacity; no visible windows/input");

        static RibbonCheckBoxItem SquareNavigationToggle(MainForm form)
        {
            var window = form.ribbon.Tabs.Single(tab => tab.Id == "tab.merging").Groups.Single(group => group.Id == "group.window");
            var backdrop = (RibbonDropDownItem)window.Items.Single(item => item.Id == "demo.window.backdrop");
            return (RibbonCheckBoxItem)backdrop.Items.Single(item => item.Id == "demo.window.backstage.squareNavigation");
        }
    }
    // Isolated, real-process acceptance path. Program only enables storage for
    // this diagnostic when an explicit settings directory is supplied.
    internal async Task RunPersistenceProbe(string phase, string resultPath)
    {
        void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        if (phase is "luna-write" or "luna-read")
            await CheckLunaPicker(phase == "luna-read", Path.GetDirectoryName(Path.GetFullPath(resultPath))!);
        else if (phase == "write")
        {
            using (var edit = ribbon.CommandCatalog.BeginCustomization(CustomizationApplicationId))
            {
                edit.Reset(); // Materialize the authored structure before staging its first override.
                edit.Draft.Ribbon!.Tabs.Single(t => t.Id == home.Id).Label = "Home saved";
                edit.Draft.Ribbon.Tabs.Add(new() { Id = "user.tab:restart", Label = "My tools", Groups = [new()
                {
                    Id = "user.group:restart", Label = "Saved group", IconCommandId = copy.Id,
                    Commands = [new() { Id = "user.command:restart", CommandId = copy.Id, Label = "Copy saved", Size = RibbonItemSize.Small }]
                }] });
                edit.Draft.Simplified = new() { Tabs = [new() { TabId = home.Id, Commands = [new() { CommandId = copy.Id, Size = RibbonItemSize.Small }] }] };
                Require(edit.Apply(), "Structural/Simplified Apply failed.");
            }
            Exception? dialogFailure = null;
            EventHandler<RibbonOptionsDialogEventArgs> opening = (_, e) => e.Dialog.Shown += (_, _) => e.Dialog.BeginInvoke(() =>
            {
                try
                {
                    var dialog = (RibbonQuickAccessCustomizationForm)e.Dialog;
                    var apply = (Button)dialog.Controls.Find("ApplyCustomization", true).Single();
                    dialog.Editor.Session.Draft.QuickAccess.Add(new() { CommandId = "demo.qat.redo" });
                    dialog.Editor.Session.Draft.QuickAccessPosition = RibbonQuickAccessPosition.BelowRibbon;
                    apply.PerformClick();
                    Require(File.ReadAllText(_customizationFile!.Path).Contains("demo.qat.redo", StringComparison.Ordinal), "Apply did not immediately save the QAT.");
                    string checkpoint = File.ReadAllText(_customizationFile.Path);
                    dialog.Editor.Session.Draft.QuickAccess.Clear();
                    dialog.SelectedPage = dialog.Pages.Single(p => p.Name == "ApplicationEditorOptions");
                    var wrap = dialog.SelectedPage.Controls.OfType<CheckBox>().Single();
                    wrap.Checked = false; apply.PerformClick(); wrap.Checked = true;
                    ((Button)dialog.CancelButton!).PerformClick();
                    Require(File.ReadAllText(_customizationFile.Path) == checkpoint, "Cancel overwrote the last applied profile.");
                }
                catch (Exception error) { dialogFailure = error; e.Dialog.Close(); }
            });
            ribbon.OptionsDialogOpening += opening;
            try { ribbon.ShowQuickAccessCustomization(this); }
            finally { ribbon.OptionsDialogOpening -= opening; }
            if (dialogFailure is not null) throw new InvalidOperationException("Options Apply/Cancel failed.", dialogFailure);
            Require(!document.WordWrap, "Editor Cancel discarded an earlier Apply.");
            ribbon.LayoutMode = RibbonLayoutMode.Simplified; ribbon.Density = RibbonDensity.Touch; ribbon.IsMinimized = true;
            var animation = ribbon.Tabs.Single(t => t.Id == "tab.merging").Groups.Single(g => g.Id == "group.ribbonAnimation");
            animation.Items.Single(i => i.Id == "demo.animation.Expressive").PerformClick();
            ((RibbonDropDownItem)animation.Items.Single(i => i.Id == "demo.animation.tabContent")).Items.Single(i => i.Id.EndsWith(".SlideDown", StringComparison.Ordinal)).PerformClick();
            _sampleAppearance.SelectTheme(RibbonBuiltInTheme.Office2010Blue);
            FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero;
            ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
            Bounds = new(70, 80, 1100, 740); WindowState = FormWindowState.Maximized;
            // Direct placement/visibility changes also persist outside a dialog.
            ribbon.QuickAccessPosition = RibbonQuickAccessPosition.TabRow; ribbon.QuickAccessVisible = false;
            Backdrop = RibbonWindowBackdrop.Mica; ribbon.Backstage.NavigationBackgroundOpacity = 0;
            ribbon.IsSimplifiedRibbonEnabled = false;
            Require(ribbon.LayoutMode == RibbonLayoutMode.Classic, "Disabled Simplified layout did not fall back to Classic.");
            await Task.Yield();
            SavePreferences();
            Require(_persistenceWarning is null, _persistenceWarning ?? "Persistence failed.");
        }
        else if (phase == "read")
        {
            Require(ribbon.LayoutMode == RibbonLayoutMode.Simplified && ribbon.Density == RibbonDensity.Touch && ribbon.IsMinimized, "Ribbon appearance did not survive restart.");
            Require(ribbon.AnimationLevel == RibbonAnimationLevel.Expressive && ribbon.TabContentAnimation == RibbonTabContentAnimation.SlideDown, "Animation choices did not survive restart.");
            Require(!document.WordWrap && WindowState == FormWindowState.Maximized, "Editor/window preferences did not survive restart.");
            Require(ribbon.QuickAccessPosition == RibbonQuickAccessPosition.TabRow && !ribbon.QuickAccessVisible, "Direct QAT preferences did not survive restart.");
            Require(Backdrop == RibbonWindowBackdrop.Mica && ribbon.Backstage.NavigationBackgroundOpacity == 0, "Backdrop/transparent navigation preferences did not survive restart.");
            Require(_sampleAppearance.SelectedTheme == RibbonBuiltInTheme.Office2010Blue && FrameAppearance == RibbonWindowFrameAppearance.Office2010Aero
                && ribbon.FileMenuMode == RibbonFileMenuMode.Backstage, "Aero/theme/File surface choices did not survive restart.");
            using var live = ribbon.CommandCatalog.BeginCustomization(CustomizationApplicationId);
            Require(live.Draft.QuickAccess.Any(q => q.CommandId == "demo.qat.redo") && live.Draft.QuickAccess.Count == 4, "QAT Apply/Cancel checkpoint was lost.");
            Require(live.Draft.Ribbon!.Tabs.Single(t => t.Id == home.Id).Label == "Home saved", "Authored tab rename was lost.");
            var group = live.Draft.Ribbon.Tabs.Single(t => t.Id == "user.tab:restart").Groups.Single();
            Require(group.Commands.Single().Id == "user.command:restart" && group.IconCommandId == copy.Id, "Custom group identities or icon were lost.");
            Require(live.Draft.Simplified!.Tabs.Single(t => t.TabId == home.Id).Commands.Single().Size == RibbonItemSize.Small, "Simplified selection was lost.");
            Require(_normalWindowBounds.Width == _startupPlacement!.Fit(Screen.FromRectangle(_startupPlacement.Bounds).WorkingArea, MinimumSize, DeviceDpi).Width, "Normal window placement was lost.");
        }
        else if (phase == "defaults")
        {
            Require(ribbon.LayoutMode == RibbonLayoutMode.Classic && ribbon.Density == RibbonDensity.Compact && !ribbon.IsMinimized, "Safe ribbon defaults were not used.");
            Require(ribbon.AnimationLevel == RibbonAnimationLevel.Subtle && ribbon.TabContentAnimation == RibbonTabContentAnimation.Fade && document.WordWrap, "Safe application defaults were not used.");
            Require(ribbon.QuickAccessItems.Count == 3 && ribbon.QuickAccessPosition == RibbonQuickAccessPosition.TitleBar && ribbon.QuickAccessVisible, "Safe customization defaults were not used.");
            Require(Backdrop == RibbonWindowBackdrop.None && ribbon.Backstage.NavigationBackgroundOpacity == 1, "Safe backdrop defaults were not used.");
            Require(FrameAppearance == RibbonWindowFrameAppearance.Standard && ribbon.FileMenuMode == RibbonFileMenuMode.CommandMenu, "Safe frame/File surface defaults were not used.");
        }
        else throw new ArgumentException("Unknown persistence probe phase: " + phase);
        File.WriteAllText(resultPath, JsonSerializer.Serialize(new { Result = "PASS", Phase = phase, Preferences = CapturePreferences(), Warning = _persistenceWarning }, new JsonSerializerOptions { WriteIndented = true }));
    }
}
