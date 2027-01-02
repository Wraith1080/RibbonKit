using System.Text.Json;
using System.Text.Json.Serialization;
using RibbonKit.WinForms;
using RibbonKit.WinForms.Showcase.Persistence;

namespace RibbonKitDesignerConsumer;

public partial class DesignerForm
{
    private sealed record Preferences(
        RibbonBuiltInTheme? Theme, int? AccentArgb, bool ColorTitleBar, bool DarkMode,
        RibbonWindowFrameAppearance Frame, RibbonWindowBackdrop Backdrop, RibbonFileMenuMode FileMenu,
        RibbonLayoutMode Layout, RibbonDensity Density, bool Minimized, RibbonQuickAccessIconAppearance QuickAccessIcons,
        int Width, int Height, int Dpi, bool Maximized);

    private static readonly JsonSerializerOptions SettingsJson = new()
    {
        WriteIndented = true, RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    // Only the interactive entry point opts in. Opening a form in the designer must never touch user files.
    internal void EnableLocalSettings(string directory)
    {
        var preferences = new ShowcaseSettingsFile(Path.Combine(directory, "DesignerSample.settings.json"));
        var customization = new ShowcaseSettingsFile(Path.Combine(directory, "DesignerSample.ribbon.json"));
        ribbon.CustomizationApplicationId = "RibbonKit.WinForms.DesignerSample";
        var level = ribbon.AnimationLevel;
        ribbon.AnimationLevel = RibbonAnimationLevel.None;
        string? warning;
        try
        {
            warning = customization.Load(json =>
            {
                using var session = ribbon.CommandCatalog.BeginCustomization(ribbon.CustomizationApplicationId);
                session.ImportJson(json);
                if (!session.Apply()) throw new InvalidOperationException("Could not apply ribbon customization.");
            });
            var problem = preferences.Load(RestorePreferences);
            warning ??= problem;
        }
        finally
        {
            ribbon.AnimationLevel = level;
            SynchronizeThemeGallery();
        }
        if (warning is not null) statusLabel.Text = warning;

        bool queued = false, customized = false;
        ribbon.CustomizationApplied += CustomizationChanged;
        ribbon.QuickAccessPositionChanged += CustomizationChanged;
        ribbon.QuickAccessVisibleChanged += CustomizationChanged;
        ribbon.QuickAccessIconAppearanceChanged += QueueSave;
        ribbon.ThemeChanged += QueueSave;
        ribbon.LayoutModeChanged += QueueSave;
        ribbon.DensityChanged += QueueSave;
        ribbon.IsMinimizedChanged += QueueSave;
        ribbon.FileMenuModeChanged += QueueSave;
        FrameAppearanceChanged += QueueSave;
        BackdropChanged += QueueSave;
        ResizeEnd += QueueSave;
        FormClosed += (_, _) => Save();

        void CustomizationChanged(object? sender, EventArgs e)
        {
            customized = true;
            QueueSave(sender, e);
        }

        // A single theme or customization commit can raise several events before it finishes.
        void QueueSave(object? sender, EventArgs e)
        {
            if (queued || !IsHandleCreated || Disposing) return;
            queued = true;
            BeginInvoke(() => { queued = false; if (!IsDisposed && !Disposing) Save(); });
        }

        void Save()
        {
            var error = preferences.Save(JsonSerializer.Serialize(CapturePreferences(), SettingsJson));
            if (customized)
            {
                try
                {
                    using var session = ribbon.CommandCatalog.BeginCustomization(ribbon.CustomizationApplicationId);
                    var problem = customization.Save(session.ExportJson());
                    customized = problem is not null;
                    error ??= problem;
                }
                catch (Exception ex) when (ex is InvalidOperationException or ArgumentException) { error ??= ex.Message; }
            }
            if (error is not null) statusLabel.Text = error;
        }
    }

    private Preferences CapturePreferences()
    {
        var appearance = _sampleAppearance!;
        var size = WindowState == FormWindowState.Normal ? Size : RestoreBounds.Size;
        return new(appearance.SelectedTheme, appearance.AccentOverride?.ToArgb(), appearance.ColorTitleBar,
            appearance.DarkMode, FrameAppearance, Backdrop, ribbon.FileMenuMode, ribbon.LayoutMode, ribbon.Density,
            ribbon.IsMinimized, ribbon.QuickAccessIconAppearance, size.Width, size.Height, DeviceDpi,
            WindowState == FormWindowState.Maximized);
    }

    private void RestorePreferences(string json)
    {
        var saved = JsonSerializer.Deserialize<Preferences>(json, SettingsJson) ?? throw new JsonException();
        if (saved.AccentArgb is { } color && Color.FromArgb(color).A != 255 ||
            saved.Theme is { } theme && !Enum.IsDefined(theme) || !Enum.IsDefined(saved.Frame) ||
            !Enum.IsDefined(saved.Backdrop) || !Enum.IsDefined(saved.FileMenu) || !Enum.IsDefined(saved.Layout) ||
            !Enum.IsDefined(saved.Density) || !Enum.IsDefined(saved.QuickAccessIcons) ||
            saved.Width is < 1 or > 100000 || saved.Height is < 1 or > 100000 || saved.Dpi is < 48 or > 960)
            throw new JsonException("Invalid Designer Sample preferences.");
        var appearance = _sampleAppearance!;
        appearance.SelectTheme(saved.Theme);
        appearance.SelectAccent(saved.AccentArgb is { } argb ? Color.FromArgb(argb) : null);
        appearance.SetDarkMode(saved.DarkMode);
        appearance.SetColorTitleBar(saved.ColorTitleBar);
        FrameAppearance = saved.Frame;
        Backdrop = saved.Backdrop;
        ribbon.FileMenuMode = saved.FileMenu;
        ribbon.LayoutMode = saved.Layout;
        ribbon.Density = saved.Density;
        ribbon.IsMinimized = saved.Minimized;
        ribbon.QuickAccessIconAppearance = saved.QuickAccessIcons;
        Load += (_, _) =>
        {
            var area = Screen.FromControl(this).WorkingArea;
            int ScaleLength(int length) => (int)Math.Round((double)length * DeviceDpi / saved.Dpi);
            Size = new(Math.Min(area.Width, ScaleLength(saved.Width)), Math.Min(area.Height, ScaleLength(saved.Height)));
            CenterToScreen();
            if (saved.Maximized) WindowState = FormWindowState.Maximized;
        };
    }
}
