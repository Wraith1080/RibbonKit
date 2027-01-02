using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class DesignerForm
{
    private void VerifyAuthoredThemeGallery()
    {
        Require(themeGallery.Items.SequenceEqual(new[] {
            applicationThemeTile, windowsXpLunaBlueThemeTile, office2007ThemeTile,
            office2010ThemeTile, office2013ThemeTile, office2019ThemeTile,
            office2021ThemeTile, office2024ThemeTile, office2024FlatThemeTile
        }), "Available themes plus Application Reset");
        Require(themeGallery.SelectedItem == office2024ThemeTile && ribbon.BuiltInTheme == RibbonBuiltInTheme.Office2024Light,
            "Startup theme selection");
        Require(!lunaFrameToggle.Enabled && !lunaFrameToggle.Checked && lunaFrameToggle.Icon is RibbonSvgIcon &&
            lunaFrameToggle.SimplifiedPlacement == RibbonSimplifiedPlacement.Inline, "Luna frame starts unavailable on Office");
    }

    internal void VerifyLunaTheme(string directory)
    {
        VerifyAuthoredThemeGallery();
        Directory.CreateDirectory(directory);
        StartPosition = FormStartPosition.Manual;
        Location = new(-16000, -16000);
        ShowInTaskbar = false;
        ribbon.AnimationLevel = RibbonAnimationLevel.None;
        Show();
        // Keep the Themes group expanded in the capture and give its popup a visible anchor.
        ClientSize = new((int)Math.Ceiling(1440 * DeviceDpi / 96d), 620);
        ribbon.IsMinimized = false;
        using var grid = new PropertyGrid { PropertySort = PropertySort.Alphabetical, Size = new(460, 580) };
        using var host = new Form { StartPosition = FormStartPosition.Manual, Location = Location, ShowInTaskbar = false };
        host.Controls.Add(grid);
        host.Show();
        System.ComponentModel.PropertyDescriptor SelectProperty(object target, string name, object value)
        {
            grid.SelectedObject = target;
            var root = grid.SelectedGridItem!;
            while (root.Parent is { } parent) root = parent;
            var row = root.GridItems.Cast<GridItem>().Single(item => item.PropertyDescriptor?.Name == name);
            grid.SelectedGridItem = row;
            var property = row.PropertyDescriptor!;
            var choice = property.Converter.GetStandardValues()!.Cast<object?>().Single(item => Equals(item, value));
            property.SetValue(target, choice);
            grid.Refresh();
            Require(Equals(grid.SelectedGridItem?.Value, value) && property.ShouldSerializeValue(target), name);
            return property;
        }

        var file = ribbon.FileMenuMode;
        var notes = ((BackstageInfoControl)infoPage.Content!).NotesEditor;
        var handle = notes.Handle;
        darkModeToggle.PerformClick();
        var frame = SelectProperty(this, nameof(FrameAppearance), RibbonWindowFrameAppearance.Luna);
        var theme = SelectProperty(ribbon, nameof(ribbon.BuiltInTheme), RibbonBuiltInTheme.WindowsXpLunaBlue);
        ribbon.SelectedTab = viewTab;
        Application.DoEvents();
        Require(themeGallery.SelectedItem == windowsXpLunaBlueThemeTile && ribbon.Theme.BackstageStyle == RibbonBackstageStyle.Luna,
            "Properties selects the authored Luna tile.");
        Require(windowsXpLunaBlueThemeTile.Icon is RibbonSvgIcon && windowsXpLunaBlueThemeTile.Text == "Windows XP Luna Blue",
            "Luna tile has the full label and preview artwork.");
        Require(ribbon.DarkMode && !darkModeToggle.Checked && !darkModeToggle.Enabled, "Retained dark preference");
        var effectiveLuna = SystemInformation.HighContrast ? RibbonWindowFrameAppearance.Standard : RibbonWindowFrameAppearance.Luna;
        Require(lunaFrameToggle.Enabled && lunaFrameToggle.Checked && EffectiveFrameAppearance == effectiveLuna, "Integrated frame");
        using (var image = new Bitmap(ribbon.Width, ribbon.Height))
        {
            ribbon.DrawToBitmap(image, ribbon.ClientRectangle);
            image.Save(Path.Combine(directory, "designer-sample.png"));
        }
        theme.ResetValue(ribbon);
        frame.ResetValue(this);
        SynchronizeThemeGallery();
        Require(themeGallery.SelectedItem == applicationThemeTile && !theme.ShouldSerializeValue(ribbon) &&
            FrameAppearance == RibbonWindowFrameAppearance.Standard && !frame.ShouldSerializeValue(this), "Properties Reset");
        office2010ThemeTile.PerformClick();
        Require(darkModeToggle.Enabled && darkModeToggle.Checked && themeGallery.SelectedItem == office2010ThemeTile &&
            ribbon.BuiltInTheme == RibbonBuiltInTheme.Office2010Blue, "Office gallery selection and dark preference");
        host.Close();
        foreach (var mode in new[] { RibbonLayoutMode.Classic, RibbonLayoutMode.Simplified })
        {
            ribbon.LayoutMode = mode;
            Application.DoEvents();
            themeGallery.PerformClick();
            try
            {
                Require(themeGallery.IsDropDownOpen, $"Open the {mode} theme gallery");
                windowsXpLunaBlueThemeTile.PerformClick();
            }
            finally { themeGallery.CloseDropDown(); }
            Require(ribbon.BuiltInTheme == RibbonBuiltInTheme.WindowsXpLunaBlue && themeGallery.SelectedItem == windowsXpLunaBlueThemeTile &&
                statusLabel.Text == "Theme: Windows XP Luna Blue", $"Commit Luna from the {mode} gallery");
            Require(ribbon.DarkMode && !darkModeToggle.Enabled && !darkModeToggle.Checked &&
                FrameAppearance == RibbonWindowFrameAppearance.Standard, "Luna keeps dark and frame preferences independent");
            purpleAccentTile.PerformClick();
            Require(themeGallery.SelectedItem == windowsXpLunaBlueThemeTile && lunaFrameToggle.Enabled &&
                !lunaFrameToggle.Checked && !aeroFrameToggle.Enabled, "Accent change retains Luna and its frame option");
            var backdrop = Backdrop;
            bool colored = colorTitleBarToggle.Checked;
            lunaFrameToggle.PerformClick();
            Require(lunaFrameToggle.Checked && FrameAppearance == RibbonWindowFrameAppearance.Luna &&
                EffectiveFrameAppearance == effectiveLuna, $"Enable the {mode} Luna frame");
            office2010ThemeTile.PerformClick();
            Require(!lunaFrameToggle.Enabled && lunaFrameToggle.Checked && aeroFrameToggle.Enabled &&
                EffectiveFrameAppearance == RibbonWindowFrameAppearance.Standard, "Office suspends the Luna frame");
            windowsXpLunaBlueThemeTile.PerformClick();
            Require(lunaFrameToggle.Enabled && lunaFrameToggle.Checked && EffectiveFrameAppearance == effectiveLuna,
                "Returning to Luna restores the frame");
            lunaFrameToggle.PerformClick();
            Require(!lunaFrameToggle.Checked && FrameAppearance == RibbonWindowFrameAppearance.Standard &&
                Backdrop == backdrop && colorTitleBarToggle.Checked == colored, "Frame, backdrop and title color are independent");
            applicationThemeTile.PerformClick();
            Require(ribbon.BuiltInTheme is null && themeGallery.SelectedItem == applicationThemeTile && darkModeToggle.Checked,
                "Application theme restores the dark preference after Luna");
        }
        Require(notes.Handle == handle && ribbon.FileMenuMode == file, "Native page handle and File mode");
        File.WriteAllText(Path.Combine(directory, "result.log"), $"PASS: Classic and Simplified Luna tile, PropertyGrid selection, accent, frame, Reset, Office return and page retention at {DeviceDpi} DPI.");
    }

    internal void VerifyThemeGallery(string directory)
    {
        Directory.CreateDirectory(directory);
        var tabs = ribbon.Tabs.ToArray(); var groups = tabs.SelectMany(t => t.Groups).ToArray();
        var commands = groups.SelectMany(g => g.Items).ToArray(); var qat = ribbon.QuickAccessItems.ToArray();
        var pages = ribbon.Backstage.Items.ToArray(); var fileMode = ribbon.FileMenuMode;
        Require(tabs.Select(t => t.Text).SequenceEqual(new[] { "Home", "Edit", "Gallery", "View", "Control Samples" }), "Authored startup tabs");
        Require(viewTab.Groups.SequenceEqual(new[] { themesGroup, accentGroup }) && themesGroup.Items.SequenceEqual(new RibbonItem[] { themeGallery, aeroFrameToggle, lunaFrameToggle, acrylicBackdropToggle, micaBackdropToggle }), "Authored View theme and accent groups");
        VerifyAuthoredThemeGallery();
        Require(TitleBarColor.IsEmpty, "Authored sample follows the theme's caption/header colors");
        var nodes = Descendants(ribbon.Tabs).ToArray();
        Require(nodes.All(n => !string.IsNullOrWhiteSpace(n.Id)) && nodes.Select(n => n.Id).Distinct().Count() == nodes.Length, "Unique authored IDs");
        StartPosition = FormStartPosition.Manual; Location = new(-16000, -16000); ShowInTaskbar = false;
        Show(); Application.DoEvents();
        var notes = ((BackstageInfoControl)infoPage.Content!).NotesEditor;
        notes.Text = "Theme selection retains native content"; notes.Select(3, 6);
        var notesHandle = notes.Handle; var pageParent = notes.Parent;
        var name = nameField.Value; var choice = fontField.SelectedIndex;
        var stylesSelection = documentStylesGallery.SelectedItem;
        var application = ribbon.Theme with { Accent = Color.DarkViolet, WindowCornerPreference = RibbonWindowCornerPreference.SmallRounded };
        ribbon.Theme = application;
        // Entering View follows programmatic theme changes without committing a
        // different theme. Hover/preview likewise leaves application policy alone.
        ribbon.SelectedTab = viewTab;
        Require(ReferenceEquals(themeGallery.SelectedItem, applicationThemeTile) && ReferenceEquals(application, ribbon.Theme), "View entry synchronizes without applying a theme");
        // Keep both galleries inline and sample the empty tab band beyond the View header.
        ClientSize = new Size((int)Math.Ceiling(1440 * DeviceDpi / 96d), ClientSize.Height);
        var log = new List<string>();
        foreach (var mode in Enum.GetValues<RibbonLayoutMode>())
        {
            ribbon.LayoutMode = mode;
            foreach (var (tile, selected, theme, corner) in new[]
            {
                (office2013ThemeTile, (RibbonBuiltInTheme?)RibbonBuiltInTheme.Office2013Light, RibbonThemes.Office2013Light, RibbonWindowCornerPreference.Square),
                (office2019ThemeTile, (RibbonBuiltInTheme?)RibbonBuiltInTheme.Office2019Light, RibbonThemes.Office2019Light, RibbonWindowCornerPreference.Square),
                (office2021ThemeTile, (RibbonBuiltInTheme?)RibbonBuiltInTheme.Office2021Light, RibbonThemes.Office2021Light, RibbonWindowCornerPreference.Square),
                (office2024ThemeTile, (RibbonBuiltInTheme?)RibbonBuiltInTheme.Office2024Light, RibbonThemes.Office2024Light, RibbonWindowCornerPreference.SystemDefault),
                (office2024FlatThemeTile, (RibbonBuiltInTheme?)RibbonBuiltInTheme.Office2024Flat, RibbonThemes.Office2024Flat, RibbonWindowCornerPreference.SystemDefault),
                (applicationThemeTile, (RibbonBuiltInTheme?)null, application, RibbonWindowCornerPreference.SmallRounded)
            })
            {
                tile.PerformClick();
                Require(ribbon.BuiltInTheme == selected && ReferenceEquals(theme, ribbon.Theme) && ReferenceEquals(tile, themeGallery.SelectedItem), "Gallery commit applies exactly its public theme choice");
                Require(EffectiveWindowCornerPreference == corner, "Theme corner policy follows the gallery choice");
                Require(ReferenceEquals(ribbon.SelectedTab, viewTab), "View remains selected after theme commit");
                Require(statusLabel.Text == "Theme: " + tile.Text, "Selection status");
                AssertRetained();
                using var image = new Bitmap(ribbon.Width, ribbon.Height);
                ribbon.DrawToBitmap(image, new(Point.Empty, image.Size));
                if (selected is not null)
                {
                    var caption = theme.TitleBarBackground.IsEmpty ? theme.Background : theme.TitleBarBackground;
                    var body = theme.BodyBackground?.Start ?? theme.Surface;
                    int headerY = (int)Math.Round(48 * DeviceDpi / 96d);
                    Require(image.GetPixel(image.Width / 2, 2).ToArgb() == caption.ToArgb(), "Default caption uses the selected theme background");
                    Require(image.GetPixel(image.Width / 2, headerY).ToArgb() == theme.Background.ToArgb(), "Default tab band uses the selected theme background");
                    if (mode == RibbonLayoutMode.Classic)
                        Require(image.GetPixel(image.Width - 30, (int)Math.Round(100 * DeviceDpi / 96d)).ToArgb() == body.ToArgb(), "Ribbon body follows the selected theme fill");
                }
                image.Save(Path.Combine(directory, $"{mode}-{tile.Id}.png"));
                log.Add($"PASS: {mode}/{tile.Text}; selected tile, theme/application Reset, corner policy and authored/native state retained");
            }
        }
        WindowCornerPreference = RibbonWindowCornerPreference.Rounded;
        office2019ThemeTile.PerformClick();
        Require(EffectiveWindowCornerPreference == RibbonWindowCornerPreference.Rounded, "Explicit Form corner override survives a theme choice");
        WindowCornerPreference = null;
        Require(EffectiveWindowCornerPreference == RibbonWindowCornerPreference.Square, "Form Reset follows selected theme");
        // Exercise the original inline source's expand route. Simplified uses a
        // projected launcher; its source commit/state checks are covered above.
        ribbon.AnimationLevel = RibbonAnimationLevel.None;
        ribbon.LayoutMode = RibbonLayoutMode.Classic;
        ribbon.IsMinimized = false;
        ribbon.SelectedTab = viewTab;
        Application.DoEvents();
        bool opening = false, closed = false;
        themeGallery.DropDownOpening += (_, _) => opening = true;
        themeGallery.DropDownClosed += (_, _) => closed = true;
        themeGallery.PerformClick();
        Require(themeGallery.IsDropDownOpen, $"Built-in gallery expands (opening={opening}, closed={closed})");
        office2021ThemeTile.PerformClick(); themeGallery.CloseDropDown();
        Require(ReferenceEquals(RibbonThemes.Office2021Light, ribbon.Theme), "Expanded gallery source selects Office 2021 Light");
        applicationThemeTile.PerformClick();
        Require(ReferenceEquals(application, ribbon.Theme), "Gallery restores the authored application theme");
        AssertRetained();
        log.Add($"PASS: built-in expanded gallery; explicit Form override/Reset; actual DPI={DeviceDpi}; offscreen direct paint only, actual VS and physical input not run");
        foreach (var mode in Enum.GetValues<RibbonLayoutMode>())
        foreach (var themeTile in new[] { office2013ThemeTile, office2019ThemeTile, office2021ThemeTile, office2024ThemeTile, office2024FlatThemeTile })
        {
            ribbon.LayoutMode = mode; themeTile.PerformClick();
            var selectedTheme = _sampleAppearance!.SelectedTheme; var baseAccent = ribbon.Theme.Accent;
            foreach (var (tile, color) in AccentChoices)
            {
                tile.PerformClick();
                Require(ribbon.Theme.Accent == color && ReferenceEquals(accentGallery.SelectedItem, tile) && ReferenceEquals(themeGallery.SelectedItem, themeTile), "Accent choice retains selected theme family and gallery selection");
                colorTitleBarToggle.PerformClick();
                Require(colorTitleBarToggle.Checked && TitleBarColor == color && ribbon.Theme.TitleBarForeground == Color.White, "Colored title follows accent with white ink");
                AssertRetained();
                colorTitleBarToggle.PerformClick();
                Require(!colorTitleBarToggle.Checked && TitleBarColor.IsEmpty && ribbon.Theme.TitleBarForeground.IsEmpty && ribbon.Theme.Accent == color, "Title toggle restores previous roles without resetting the accent");
            }
            defaultAccentTile.PerformClick();
            Require(ribbon.Theme.Accent == baseAccent && ribbon.BuiltInTheme == selectedTheme && ReferenceEquals(accentGallery.SelectedItem, defaultAccentTile), "Independent default accent restores theme ownership");
            log.Add($"PASS: {mode}/{themeTile.Text}; all six accent actions, selected family retained, title toggle/white ink, independent default/off and native/model retention");
        }
        ribbon.LayoutMode = RibbonLayoutMode.Classic;
        foreach (var (tile, captureName) in new[] { (office2013ThemeTile, "designer-accent-title"), (office2019ThemeTile, "designer-2019-accent-title"), (office2021ThemeTile, "designer-2021-accent-title"), (office2024ThemeTile, "designer-2024-accent-title"), (office2024FlatThemeTile, "designer-2024-flat-accent-title") })
        {
            tile.PerformClick(); purpleAccentTile.PerformClick();
            if (!colorTitleBarToggle.Checked) colorTitleBarToggle.PerformClick();
            using var capture = new Bitmap(ribbon.Width, ribbon.Height);
            ribbon.DrawToBitmap(capture, new(Point.Empty, capture.Size)); capture.Save(Path.Combine(directory, captureName + ".png"));
        }
        foreach (var (tile, family, captureName) in new[]
        {
            (office2007ThemeTile, RibbonBuiltInTheme.Office2007Blue, "designer-2007-black"),
            (office2010ThemeTile, RibbonBuiltInTheme.Office2010Blue, "designer-2010-black"),
            (office2013ThemeTile, RibbonBuiltInTheme.Office2013Light, "designer-2013-dark"),
            (office2019ThemeTile, RibbonBuiltInTheme.Office2019Light, "designer-2019-dark"),
            (office2021ThemeTile, RibbonBuiltInTheme.Office2021Light, "designer-2021-dark"),
            (office2024ThemeTile, RibbonBuiltInTheme.Office2024Light, "designer-2024-dark"),
            (office2024FlatThemeTile, RibbonBuiltInTheme.Office2024Flat, "designer-2024-flat-dark")
        })
        {
            tile.PerformClick(); purpleAccentTile.PerformClick();
            var activeCaption = TitleBarColor;
            var existingBackdrop = Backdrop;
            darkModeToggle.PerformClick();
            Require(darkModeToggle.Enabled && darkModeToggle.Checked && ReferenceEquals(themeGallery.SelectedItem, tile), "Dark Mode keeps the selected family tile");
            var dark = RibbonThemes.GetPalette(family, true);
            Require(ribbon.Theme.Surface == dark.Surface && ribbon.Theme.BodyBorder == dark.BodyBorder && ribbon.Theme.PopupShadowEnabled == dark.PopupShadowEnabled &&
                TitleBarColor == activeCaption && Backdrop == existingBackdrop, "Dark palette keeps the family chrome, caption accent and material");
            AssertRetained();
            using var capture = new Bitmap(ribbon.Width, ribbon.Height);
            ribbon.DrawToBitmap(capture, new(Point.Empty, capture.Size));
            capture.Save(Path.Combine(directory, captureName + ".png"));
            if (dark.AeroFrameAppearance is not null)
            {
                colorTitleBarToggle.PerformClick();
                defaultAccentTile.PerformClick();
                ribbon.DrawToBitmap(capture, new(Point.Empty, capture.Size));
                capture.Save(Path.Combine(directory, captureName + "-default.png"));
                Require(aeroFrameToggle.Enabled && statusStrip.ForeColor == dark.HeaderForeground,
                    "Legacy Black keeps the Aero toggle and light ink on the dark status strip");
                aeroFrameToggle.PerformClick();
                Require(FrameAppearance == RibbonWindowFrameAppearance.Office2010Aero, "Legacy Black keeps the requested Aero frame");
                ribbon.IsBackstageOpen = true;
                Require(ribbon.IsBackstageOpen && ReferenceEquals(ribbon.Backstage.SelectedPage, infoPage), "Legacy Backstage opens on the authored Info page");
                Require(notes.ForeColor == dark.Foreground && notes.BackColor == dark.EditorBackground,
                    "Legacy Black uses dark ink on the light native Backstage editor");
                var surface = Controls.Cast<Control>().Single(control => control.Visible && control.AccessibleName == "Backstage");
                using var backstage = new Bitmap(surface.Width, surface.Height);
                surface.DrawToBitmap(backstage, surface.ClientRectangle);
                backstage.Save(Path.Combine(directory, captureName + "-backstage-aero.png"));
                ribbon.IsBackstageOpen = false;
                aeroFrameToggle.PerformClick();
                colorTitleBarToggle.PerformClick();
                AssertRetained();
            }
            if (dark.BackstageStyle == RibbonBackstageStyle.Classic)
            {
                ribbon.IsBackstageOpen = true;
                Require(ribbon.IsBackstageOpen && ReferenceEquals(ribbon.Backstage.SelectedPage, infoPage), "Classic Backstage opens on the authored Info page");
                Require(notes.BackColor == dark.EditorBackground && notes.ForeColor == dark.Foreground,
                    "The hosted Info editor adopts the effective dark palette");
                var surface = Controls.Cast<Control>().Single(control => control.Visible && control.AccessibleName == "Backstage");
                using var backstage = new Bitmap(surface.Width, surface.Height);
                surface.DrawToBitmap(backstage, surface.ClientRectangle);
                Require(backstage.GetPixel(8, backstage.Height / 2).ToArgb() == dark.BackstageNavigationBackground.ToArgb(),
                    "Classic Backstage uses the neutral dark rail with an application accent");
                backstage.Save(Path.Combine(directory, captureName + "-backstage.png"));
                ribbon.IsBackstageOpen = false;
                AssertRetained();
            }
            darkModeToggle.PerformClick();
            Require(!darkModeToggle.Checked && ribbon.Theme.Surface == RibbonThemes.GetPalette(family).Surface, "Dark Mode off restores the family light palette");
            log.Add($"PASS: packaged Dark Mode keeps the {tile.Text} tile, chrome, accent, requested material and native content while switching in both directions.");
        }
        using var contentProbe = new AppearanceProbe();
        using var page = new RibbonBackstagePageItem { Text = "Appearance probe", Content = contentProbe };
        ribbon.Backstage.Items.Add(page);
        using var options = new RibbonQuickAccessCustomizationForm(ribbon, "ribbonkit.designersample.appearance");
        var optionsProbe = new OptionsAppearanceProbe { Text = "Appearance probe" };
        options.Pages.Add(optionsProbe);
        Require(contentProbe.Appearance is { Surface: RibbonContentSurface.BackstagePage, IsDarkPalette: false }, "A package-only Backstage control receives its initial palette");
        Require(optionsProbe.Appearance is { Surface: RibbonContentSurface.OptionsPage, IsDarkPalette: false }, "A package-only Options page receives its initial palette");
        darkModeToggle.PerformClick();
        Require(contentProbe.Appearance is { IsDarkPalette: true, IsDarkBackground: true } && contentProbe.BackColor == contentProbe.Appearance.BackgroundColor,
            "A package-only Backstage control can apply its host's dark palette while hidden");
        Require(optionsProbe.Appearance is { IsDarkPalette: true, IsDarkBackground: true } && optionsProbe.BackColor == options.BackColor,
            "A package-only Options page follows its dialog's dark palette while hidden");
        darkModeToggle.PerformClick();
        Require(contentProbe.Appearance is { IsDarkPalette: false } && optionsProbe.Appearance is { IsDarkPalette: false },
            "Package-only Backstage and Options pages return to their light palettes");
        log.Add("PASS: package-only Backstage and Options pages receive the initial palette and both Dark Mode transitions.");
        VerifyPopupOptionsAppearance(directory, log);
        log.Add("PASS: retained Paste options and Select options follow Dark Mode and the Office 2007/2010 popup palettes. Paste keeps both editor handles and its draft.");
        File.WriteAllLines(Path.Combine(directory, "result.log"), log);

        void AssertRetained()
        {
            Require(tabs.SequenceEqual(ribbon.Tabs) && groups.SequenceEqual(ribbon.Tabs.SelectMany(t => t.Groups)) && commands.SequenceEqual(ribbon.Tabs.SelectMany(t => t.Groups).SelectMany(g => g.Items)), "Authored tab/group/command identities and ordering");
            Require(qat.SequenceEqual(ribbon.QuickAccessItems) && pages.SequenceEqual(ribbon.Backstage.Items) && ribbon.FileMenuMode == fileMode, "QAT/pages/File routing");
            Require(notes.Handle == notesHandle && ReferenceEquals(notes.Parent, pageParent) && notes.Text == "Theme selection retains native content" && notes.SelectionStart == 3 && notes.SelectionLength == 6, "Native page handle/parent/text/selection");
            Require(nameField.Value == name && fontField.SelectedIndex == choice && ReferenceEquals(documentStylesGallery.SelectedItem, stylesSelection), "Native fields and existing gallery selection");
        }
    }

    private void VerifyPopupOptionsAppearance(string directory, List<string> log)
    {
        ribbon.SelectedTab = homeTab;
        var paste = (PopupOptionsControl)pasteSplitButton.Content!;
        var select = (PopupOptionsControl)selectDropdown.Content!;
        paste.ValueEditor.Text = "Retained paste value";
        paste.ModeEditor.SelectedIndex = 1;
        nint valueHandle = 0, modeHandle = 0;

        foreach (var (tile, dark, state) in new[]
        {
            (office2024ThemeTile, false, "light"),
            (office2024ThemeTile, true, "dark"),
            (office2024FlatThemeTile, true, "flat-dark"),
            (office2007ThemeTile, false, "2007-blue"),
            (office2010ThemeTile, false, "2010-blue"),
            (office2024ThemeTile, false, "light-restored")
        })
        {
            tile.PerformClick();
            if (darkModeToggle.Checked != dark) darkModeToggle.PerformClick();
            var theme = ribbon.Theme;
            var fieldBackground = theme.EditorBackground.IsEmpty ? theme.Surface : theme.EditorBackground;
            var fieldForeground = theme.EditorForeground.IsEmpty ? theme.Foreground : theme.EditorForeground;
            var fieldBorder = theme.EditorBorder.IsEmpty ? theme.Border : theme.EditorBorder;
            Require(paste.Parent is null && select.Parent is null && SameColor(paste.BackColor, select.BackColor) &&
                SameColor(paste.Heading.ForeColor, theme.Foreground) && SameColor(select.Heading.ForeColor, theme.Foreground),
                "Both retained bodies apply the new theme while closed.");
            if (tile == office2024ThemeTile || tile == office2024FlatThemeTile)
                Require(SameColor(paste.BackColor, theme.PopupBackground.IsEmpty ? theme.Surface : theme.PopupBackground),
                    "Paste options uses the Office 2024 popup background.");
            else
                Require(!SameColor(paste.BackColor, theme.Surface), "Paste options picks up the legacy popup tint.");

            bool verifyOpening = tile == office2007ThemeTile;
            if (verifyOpening) ribbon.AnimationLevel = RibbonAnimationLevel.Expressive;
            pasteSplitButton.ShowDropDown();
            Require(pasteSplitButton.IsDropDownOpen && paste.Parent is not null, "Paste options opens with the themed body.");
            if (verifyOpening)
            {
                if (ribbon.IsAnimating)
                {
                    using var opening = new Bitmap(paste.Width, paste.Height);
                    paste.DrawToBitmap(opening, paste.ClientRectangle);
                    VerifyValueBorder(paste, opening, fieldBorder);
                    opening.Save(Path.Combine(directory, "designer-paste-options-2007-blue-opening.png"));
                    log.Add("PASS: the Office 2007 Value border uses the editor palette during active popup opening.");
                }
                else log.Add("LIMIT: Office 2007 popup animation was inactive in this run.");
                ribbon.AnimationLevel = RibbonAnimationLevel.None;
                Require(!ribbon.IsAnimating && pasteSplitButton.IsDropDownOpen, "Finishing the opening motion keeps the native popup open.");
            }
            if (valueHandle == 0)
            {
                valueHandle = paste.ValueEditor.Handle;
                modeHandle = paste.ModeEditor.Handle;
                paste.ValueEditor.Select(2, 4);
            }
            Require(valueHandle == paste.ValueEditor.Handle && modeHandle == paste.ModeEditor.Handle &&
                paste.ValueEditor.Text == "Retained paste value" && paste.ModeEditor.SelectedIndex == 1 &&
                paste.ValueEditor.SelectionStart == 2 && paste.ValueEditor.SelectionLength == 4,
                "Changing the theme preserves both editor handles and the native draft.");
            Require(SameColor(paste.ValueEditor.BackColor, fieldBackground) && SameColor(paste.ModeEditor.BackColor, fieldBackground) &&
                SameColor(paste.ValueEditor.ForeColor, fieldForeground) && SameColor(paste.ModeEditor.ForeColor, fieldForeground) &&
                SameColor(paste.ApplyButton.BackColor, theme.OptionsAppearance?.ButtonBackground?.Start ?? fieldBackground),
                "Paste options applies the editor and button palette.");

            using var capture = new Bitmap(paste.Width, paste.Height);
            paste.DrawToBitmap(capture, paste.ClientRectangle);
            Require(SameColor(capture.GetPixel(4, 4), paste.BackColor), "The popup body paints its themed background.");
            VerifyValueBorder(paste, capture, fieldBorder);
            var mode = paste.ModeEditor.Bounds;
            // Flat and legacy themes give the arrow its own idle button fill. Compare the
            // button area with the public editor-button renderer and its gutter with the field.
            int width = SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi);
            using var button = new Bitmap(width - 1, mode.Height - 2);
            using (var graphics = Graphics.FromImage(button))
            using (var renderer = new RibbonRenderer())
                RibbonContentTheming.DrawSpinButton(renderer, new(graphics, new(Point.Empty, button.Size),
                    theme, paste.ModeEditor.Font, DeviceDpi), up: false);
            Require(SameColor(capture.GetPixel(mode.Right - 2, mode.Top + mode.Height / 2), fieldBackground) &&
                SameColor(capture.GetPixel(mode.Right - 4, mode.Top + mode.Height / 2), button.GetPixel(button.Width - 3, button.Height / 2)),
                "The Mode dropdown arrow and field gutter follow the selected editor palette.");
            capture.Save(Path.Combine(directory, $"designer-paste-options-{state}.png"));
            pasteSplitButton.CloseDropDown();
        }

        static void VerifyValueBorder(PopupOptionsControl paste, Bitmap capture, Color expected)
        {
            var frame = paste.ValueEditor.Parent!.Bounds;
            int middle = frame.Left + frame.Width / 2;
            Require(paste.ValueEditor.BorderStyle == BorderStyle.None &&
                SameColor(capture.GetPixel(middle, frame.Top), expected) &&
                SameColor(capture.GetPixel(middle, frame.Bottom - 1), expected),
                "The Value frame paints the editor palette on both edges.");
        }

        static bool SameColor(Color a, Color b) => a.ToArgb() == b.ToArgb();
    }

    private sealed class AppearanceProbe : UserControl, IRibbonAppearanceAware
    {
        internal RibbonContentAppearance? Appearance { get; private set; }
        public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance)
        {
            Appearance = appearance;
            BackColor = appearance.BackgroundColor;
        }
    }

    private sealed class OptionsAppearanceProbe : RibbonOptionsPage, IRibbonAppearanceAware
    {
        internal RibbonContentAppearance? Appearance { get; private set; }
        public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance)
        {
            Appearance = appearance;
            BackColor = appearance.BackgroundColor;
        }
    }
}
