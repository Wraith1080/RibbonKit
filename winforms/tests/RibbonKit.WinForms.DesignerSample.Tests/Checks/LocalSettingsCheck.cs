using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class DesignerForm
{
    internal static void VerifyLocalSettings(string directory)
    {
        var folder = Directory.CreateTempSubdirectory("rk-designer-");
        DesignerForm Launch()
        {
            var form = new DesignerForm { ShowInTaskbar = false, Opacity = 0 };
            form.EnableLocalSettings(folder.FullName);
            form.Show();
            return form;
        }
        try
        {
            Size size;
            string path = Path.Combine(folder.FullName, "DesignerSample.settings.json");
            using (var first = Launch())
            {
                Require(first.ribbon.FileMenuMode == RibbonFileMenuMode.Backstage && !first.lunaFrameToggle.Enabled, "First launch defaults");
                first.Size = new(760, 490);
                first.darkModeToggle.PerformClick();
                first.windowsXpLunaBlueThemeTile.PerformClick();
                first.purpleAccentTile.PerformClick();
                first.colorTitleBarToggle.PerformClick();
                first.lunaFrameToggle.PerformClick();
                first.micaBackdropToggle.PerformClick();
                first.ribbon.FileMenuMode = RibbonFileMenuMode.CommandMenu;
                first.ribbon.LayoutMode = RibbonLayoutMode.Simplified;
                first.touchModeOption.PerformClick();
                first.ribbon.IsMinimized = true;
                first.ribbon.QuickAccessPosition = RibbonQuickAccessPosition.TitleBar;
                first.ribbon.QuickAccessIconAppearance = RibbonQuickAccessIconAppearance.ForegroundTint;
                first.nameField.Value = "Document text stays local to this session";
                size = first.Size;
                Application.DoEvents();
                Require(File.Exists(path) && File.Exists(Path.Combine(folder.FullName, "DesignerSample.ribbon.json")),
                    "Preferences and customization save before the sample closes");
                first.Close();
            }
            using (var next = Launch())
            {
                Require(next.themeGallery.SelectedItem == next.windowsXpLunaBlueThemeTile && next.accentGallery.SelectedItem == next.purpleAccentTile &&
                    next.lunaFrameToggle.Enabled && next.lunaFrameToggle.Checked && next.colorTitleBarToggle.Checked &&
                    next.FrameAppearance == RibbonWindowFrameAppearance.Luna && next.Backdrop == RibbonWindowBackdrop.Mica, "Luna and accent preferences");
                Require(next.ribbon.FileMenuMode == RibbonFileMenuMode.CommandMenu && next.ribbon.IsMinimized &&
                    next.ribbon.LayoutMode == RibbonLayoutMode.Simplified && next.ribbon.Density == RibbonDensity.Touch &&
                    next.touchModeOption.Checked && next.ribbon.QuickAccessPosition == RibbonQuickAccessPosition.TitleBar &&
                    next.ribbon.QuickAccessIconAppearance == RibbonQuickAccessIconAppearance.ForegroundTint, "File, layout and Quick Access preferences");
                Require(next.Size == size && next.nameField.Value != "Document text stays local to this session", "Window size and document isolation");
                next.office2010ThemeTile.PerformClick();
                Require(next.darkModeToggle.Checked, "Stored dark preference survives Luna");
                next.Close();
            }
            using (var last = Launch())
            {
                Require(last.themeGallery.SelectedItem == last.office2010ThemeTile, "Closing flushes the last change");
                last.Close();
            }
            File.WriteAllText(path, "{broken");
            using (var fallback = Launch())
            {
                Require(fallback.themeGallery.SelectedItem == fallback.office2024ThemeTile &&
                    fallback.ribbon.QuickAccessPosition == RibbonQuickAccessPosition.TitleBar, "Damaged settings keep defaults and independent customization");
                fallback.Close();
            }
            Require(File.ReadAllText(path) == "{broken", "Keep unreadable settings intact");
            File.WriteAllText(Path.Combine(directory, "result.log"), "PASS: local settings, customization, relaunch and recovery.");
        }
        finally { folder.Delete(recursive: true); }
    }
}
