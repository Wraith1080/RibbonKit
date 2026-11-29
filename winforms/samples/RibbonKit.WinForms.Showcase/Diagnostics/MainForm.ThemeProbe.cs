namespace RibbonKit.WinForms.Showcase;

public partial class MainForm
{
    internal static void CheckOffice2007Preferences(string output, bool aero = false)
    {
        var settings = Path.Combine(output, "isolated-2007-preferences");
        using var writer = new MainForm(settings); _ = writer.Handle; writer.OnLoad(EventArgs.Empty);
        writer._themeGallery.Items.Single(i => i.Id == "demo.theme.Office2007Blue").PerformClick();
        if (aero)
        {
            writer.FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero;
            writer.ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
            writer.Backdrop = RibbonWindowBackdrop.Mica;
        }
        var route = writer.ribbon.FileMenuMode; var frame = writer.FrameAppearance; var backdrop = writer.Backdrop;
        writer._accentGallery.Items.Single(i => i.Id == "demo.accent.purple").PerformClick(); writer._titleColorToggle.PerformClick();
        using var reader = new MainForm(settings);
        if (reader._sampleAppearance.SelectedTheme != RibbonBuiltInTheme.Office2007Blue || !reader._titleColorToggle.Checked ||
            reader.ribbon.Theme.TitleBarBackgroundFill != writer.ribbon.Theme.TitleBarBackgroundFill || reader.ribbon.Theme.Accent != writer.ribbon.Theme.Accent ||
            reader.ribbon.FileMenuMode != route || reader.FrameAppearance != frame || reader.Backdrop != backdrop ||
            (aero && reader.AeroFrameTint != writer.ribbon.Theme.Accent))
            throw new InvalidOperationException("Office 2007 startup family/accent/caption/File/frame/material restore disagreed.");
        writer._titleColorToggle.PerformClick(); writer._accentGallery.Items.Single(i => i.Id == "demo.accent.default").PerformClick();
        using var reset = new MainForm(settings);
        if (reset.ribbon.BuiltInTheme != RibbonBuiltInTheme.Office2007Blue || reset._titleColorToggle.Checked || !ReferenceEquals(reset.ribbon.Theme, RibbonThemes.Office2007Blue))
            throw new InvalidOperationException("Office 2007 title/accent Reset startup restore disagreed.");
        File.AppendAllText(Path.Combine(output, "result.log"), "PASS: actual Showcase startup persistence for Office2007Blue, purple accent/caption, independent Reset and saved File/frame/material choices.\n");
    }

    internal static void CheckOffice2010Preferences(string output)
    {
        var settings = Path.Combine(output, "isolated-preferences");
        using var writer = new MainForm(settings); _ = writer.Handle; writer.OnLoad(EventArgs.Empty);
        writer._themeGallery.Items.Single(i => i.Id == "demo.theme.Office2010Blue").PerformClick();
        writer._accentGallery.Items.Single(i => i.Id == "demo.accent.purple").PerformClick();
        writer._titleColorToggle.PerformClick();
        using var reader = new MainForm(settings);
        if (reader._sampleAppearance.SelectedTheme != RibbonBuiltInTheme.Office2010Blue || !reader._titleColorToggle.Checked ||
            reader.ribbon.Theme.Accent != writer.ribbon.Theme.Accent || reader.ribbon.Theme.TitleBarBackgroundFill != writer.ribbon.Theme.TitleBarBackgroundFill ||
            !reader.TitleBarColor.IsEmpty || reader.ribbon.Theme.TitleBarForeground != Color.White)
            throw new InvalidOperationException("Office 2010 theme/accent/dimensional caption startup restore disagreed.");
        writer._titleColorToggle.PerformClick(); writer._accentGallery.Items.Single(i => i.Id == "demo.accent.default").PerformClick();
        using var reset = new MainForm(settings);
        if (reset.ribbon.BuiltInTheme != RibbonBuiltInTheme.Office2010Blue || reset._titleColorToggle.Checked || !ReferenceEquals(reset.ribbon.Theme, RibbonThemes.Office2010Blue))
            throw new InvalidOperationException("Office 2010 independent title/accent Reset startup restore disagreed.");
        File.AppendAllText(Path.Combine(output, "result.log"), "PASS: actual Showcase startup persistence for Office2010Blue, purple accent, gradient/white title, independent caption/accent Reset.\n");
    }

    internal static void CheckThemeSelectorHidden(string output)
    {
        Directory.CreateDirectory(output);
        string settings = Path.Combine(output, "isolated-preferences");
        if (Directory.Exists(settings)) throw new InvalidOperationException("Use a fresh diagnostic directory to preserve prior preferences.");
        using var writer = new MainForm(settings);
        _ = writer.Handle; writer.OnLoad(EventArgs.Empty);
        var menu = writer._themeGallery;
        RibbonBuiltInTheme[] families = [RibbonBuiltInTheme.Office2013Light, RibbonBuiltInTheme.Office2019Light, RibbonBuiltInTheme.Office2021Light, RibbonBuiltInTheme.Office2024Light, RibbonBuiltInTheme.Office2024Flat];
        foreach (var theme in families.Select(theme => (RibbonBuiltInTheme?)theme).Append(null))
        {
            string id = "demo.theme." + (theme?.ToString() ?? "application");
            menu.Items.Single(i => i.Id == id).PerformClick();
            using var reader = new MainForm(settings);
            if (writer.ribbon.BuiltInTheme != theme || reader.ribbon.BuiltInTheme != theme
                || menu.SelectedItem?.Id != id)
                throw new InvalidOperationException("Selector, selection state or startup theme restore disagreed: " + id);
            if (reader.nameInput.Value != writer.nameInput.Value || reader.fontInput.Value != writer.fontInput.Value)
                throw new InvalidOperationException("Theme selection changed application field values.");
        }
        foreach (var family in families)
        {
            menu.Items.Single(i => i.Id == "demo.theme." + family).PerformClick();
            foreach (var choice in AccentChoices.Where(c => c.Color is not null))
            {
                writer._accentGallery.Items.Single(i => i.Id == "demo.accent." + choice.Key).PerformClick();
                writer._titleColorToggle.PerformClick();
                using var reader = new MainForm(settings);
                if (writer.ribbon.Theme.Accent != choice.Color || writer.TitleBarColor != choice.Color || writer.ribbon.Theme.TitleBarForeground != Color.White
                    || writer._sampleAppearance.SelectedTheme != family || reader._sampleAppearance.SelectedTheme != family
                    || reader.ribbon.Theme.Accent != choice.Color || reader.TitleBarColor != choice.Color || !reader._titleColorToggle.Checked
                    || reader.ribbon.Theme.TitleBarForeground != Color.White || writer._themeGallery.SelectedItem?.Id != "demo.theme." + family)
                    throw new InvalidOperationException("Accent/title state or persisted restore disagreed: " + choice.Key);
                writer._titleColorToggle.PerformClick();
                if (!writer.TitleBarColor.IsEmpty || !writer.ribbon.Theme.TitleBarForeground.IsEmpty || writer.ribbon.Theme.Accent != choice.Color)
                    throw new InvalidOperationException("Turning off title color did not restore its independent roles.");
            }
            writer._accentGallery.Items.Single(i => i.Id == "demo.accent.default").PerformClick();
            if (writer.ribbon.BuiltInTheme != family) throw new InvalidOperationException("Accent Reset did not restore built-in ownership.");
        }
        writer._accentGallery.Items.Single(i => i.Id == "demo.accent.purple").PerformClick(); writer._titleColorToggle.PerformClick();
        writer.ribbon.SelectedTab = writer.ribbon.Tabs.Single(t => t.Id == "tab.merging");
        writer.StartPosition = FormStartPosition.Manual; writer.Location = new(-16000, -16000); writer.ShowInTaskbar = false;
        writer.Show(); Application.DoEvents();
        foreach (var (family, name) in new[] { (RibbonBuiltInTheme.Office2013Light, "showcase-accent-title"), (RibbonBuiltInTheme.Office2019Light, "showcase-2019-accent-title"), (RibbonBuiltInTheme.Office2021Light, "showcase-2021-accent-title"), (RibbonBuiltInTheme.Office2024Light, "showcase-2024-accent-title") })
        {
            menu.Items.Single(i => i.Id == "demo.theme." + family).PerformClick();
            writer._accentGallery.Items.Single(i => i.Id == "demo.accent.purple").PerformClick();
            using var capture = new Bitmap(writer.ribbon.Width, writer.ribbon.Height);
            writer.ribbon.DrawToBitmap(capture, new(Point.Empty, capture.Size)); capture.Save(Path.Combine(output, name + ".png"));
        }
        int themeCount = menu.Items.Count;
        foreach (var (family, captureName) in new[]
        {
            (RibbonBuiltInTheme.Office2007Blue, "showcase-2007-black"),
            (RibbonBuiltInTheme.Office2010Blue, "showcase-2010-black"),
            (RibbonBuiltInTheme.Office2013Light, "showcase-2013-dark"),
            (RibbonBuiltInTheme.Office2019Light, "showcase-2019-dark"),
            (RibbonBuiltInTheme.Office2021Light, "showcase-2021-dark"),
            (RibbonBuiltInTheme.Office2024Light, "showcase-2024-dark"),
            (RibbonBuiltInTheme.Office2024Flat, "showcase-2024-flat-dark")
        })
        {
            menu.Items.Single(i => i.Id == "demo.theme." + family).PerformClick();
            writer._accentGallery.Items.Single(i => i.Id == "demo.accent.purple").PerformClick();
            var familyTile = menu.SelectedItem;
            var caption = writer.TitleBarColor;
            var requestedBackdrop = writer.Backdrop;
            var priorFrame = writer.FrameAppearance;
            if (writer.ribbon.Theme.AeroFrameAppearance is not null) writer.FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero;
            writer._darkModeToggle.PerformClick();
            using var reader = new MainForm(settings);
            if (!reader._darkModeToggle.Checked || !reader._sampleAppearance.IsDarkPalette || reader.ribbon.Theme != writer.ribbon.Theme
                || reader._sampleAppearance.SelectedTheme != family || reader.TitleBarColor != caption
                || reader.Backdrop != requestedBackdrop || reader.ribbon.QuickAccessIconAppearance != writer.ribbon.QuickAccessIconAppearance
                || reader.FrameAppearance != writer.FrameAppearance || reader.ribbon.FileMenuMode != writer.ribbon.FileMenuMode
                || !ReferenceEquals(familyTile, menu.SelectedItem) || menu.Items.Count != themeCount)
                throw new InvalidOperationException("Dark Mode did not retain the selected family or restore the same appearance on startup.");

            using var capture = new Bitmap(writer.ribbon.Width, writer.ribbon.Height);
            writer.ribbon.DrawToBitmap(capture, new(Point.Empty, capture.Size));
            capture.Save(Path.Combine(output, captureName + ".png"));
            if (family == RibbonBuiltInTheme.Office2024Flat) writer.CheckBackstagePages(output);
            writer._darkModeToggle.PerformClick();
            writer.FrameAppearance = priorFrame;
        }
        writer.Hide();
        if (writer.Visible) throw new InvalidOperationException("Hidden theme check showed a window.");
        File.WriteAllText(Path.Combine(output, "result.log"), $"PASS: Showcase theme and accent galleries, {families.Length} theme previews, six accents, colored title, Dark Mode across all seven families, Reset, Info and Print appearance callbacks, retained fields and persisted appearance, frame and File mode. Offscreen only.");
    }

    private void CheckBackstagePages(string output)
    {
        ribbon.AnimationLevel = RibbonAnimationLevel.None;
        var pages = ribbon.Backstage.Items.OfType<RibbonBackstagePageItem>().ToArray();
        var controls = pages.Select(page => page.Content!).ToArray();
        var theme = ribbon.Theme;
        var fields = controls.SelectMany(control => control.Controls.Cast<Control>())
            .Where(control => control is TextBox or ComboBox or NumericUpDown).ToArray();
        if (controls.Length != 2 || fields.Length != 4 ||
            controls.Any(page => page is not IRibbonAppearanceAware || page.BackColor != theme.Surface || page.ForeColor != theme.Foreground) ||
            fields.Any(field => field.BackColor != theme.EditorBackground || field.ForeColor != theme.Foreground))
            throw new InvalidOperationException("Both hidden Backstage pages and their native editors must receive the Dark Mode palette.");

        ribbon.IsBackstageOpen = true;
        foreach (var page in pages)
        {
            ribbon.Backstage.SelectedPage = page;
            var content = page.Content!;
            using var image = new Bitmap(content.Width, content.Height);
            content.DrawToBitmap(image, content.ClientRectangle);
            image.Save(Path.Combine(output, $"{page.Id}-flat-dark.png"));
        }
        var handles = fields.Select(field => field.Handle).ToArray();
        var paper = fields.OfType<ComboBox>().Single();
        paper.SelectedIndex = 1;
        var notes = fields.OfType<TextBox>().Single(field => field.Multiline);
        notes.Text = "Retain these notes through the theme change.";
        notes.Select(2, 5);
        ribbon.IsBackstageOpen = false;
        _darkModeToggle.PerformClick();
        if (!handles.SequenceEqual(fields.Select(field => field.Handle)) || paper.SelectedIndex != 1 ||
            notes.Text != "Retain these notes through the theme change." || notes.SelectionStart != 2 || notes.SelectionLength != 5 ||
            fields.Any(field => field.BackColor != ribbon.Theme.Surface))
            throw new InvalidOperationException("Backstage light restore must preserve both pages' editor handles, draft and selection.");
        _darkModeToggle.PerformClick();
    }
}
