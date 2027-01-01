using RibbonKit.WinForms;

namespace IndependentConsumer;

// This file is also built on its own against the exact local NuGet package.
internal static class LunaBlueChecks
{
    internal static int Run(string directory)
    {
        Directory.CreateDirectory(directory);
        try
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            using var plain = new Form();
            using var window = new RibbonForm { FrameAppearance = RibbonWindowFrameAppearance.Luna };
            var plainBar = Create(plain);
            var ribbon = Create(window);
            const RibbonBuiltInTheme luna = RibbonBuiltInTheme.WindowsXpLunaBlue;
            var office = plainBar.Theme;
            ribbon.BuiltInTheme = luna;
            Require(!RibbonThemes.SupportsDarkMode(luna) && ribbon.DarkMode &&
                ReferenceEquals(ribbon.Theme, RibbonThemes.WindowsXpLunaBlue), "Effective light palette");
            Require(ReferenceEquals(plainBar.Theme, office), "Separate Office window");
            var expectedFrame = SystemInformation.HighContrast ? RibbonWindowFrameAppearance.Standard : RibbonWindowFrameAppearance.Luna;
            Require(window.EffectiveFrameAppearance == expectedFrame, "Luna frame");
            ribbon.IsTitleBarAccented = true;
            var caption = ribbon.Theme.TitleBarBackgroundFill;
            ribbon.AccentColor = Color.Purple;
            Require(caption is not null && ribbon.Theme.TitleBarBackgroundFill == caption &&
                ribbon.Theme.Accent.ToArgb() == Color.Purple.ToArgb(), "Fixed caption and custom selection accent");
            Capture(ribbon, "classic");
            ribbon.FileMenu.ShowDropDown();
            Application.DoEvents();
            Require(ribbon.FileMenu.IsDropDownOpen && !ribbon.IsBackstageOpen, "Application Menu");
            ribbon.FileMenu.CloseDropDown();

            using var notes = new TextBox { Text = "Retained notes", Multiline = true, Dock = DockStyle.Fill };
            using var print = new TextBox { Text = "Print settings" };
            var infoPage = new RibbonBackstagePageItem { Text = "Info", Content = notes };
            var printPage = new RibbonBackstagePageItem { Text = "Print", Content = print };
            ribbon.Backstage.Items.AddRange(infoPage, printPage);
            ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
            ribbon.FileMenu.ShowDropDown();
            Application.DoEvents();
            Require(ribbon.IsBackstageOpen && notes.Visible && !print.Visible, "Backstage Info");
            var handle = notes.Handle;
            var parent = notes.Parent;
            var back = (Button)window.Controls.Find("ribbon.backstage.back", true).Single();
            Capture(back.Parent!, "backstage");
            ribbon.Backstage.SelectedPage = printPage;
            Require(print.Visible && !notes.Visible, "Single active page");
            ribbon.Backstage.SelectedPage = infoPage;
            back.PerformClick();
            Require(!ribbon.IsBackstageOpen && ribbon.IsTitleBarAccented, "Back restores ribbon");
            ribbon.LayoutMode = RibbonLayoutMode.Simplified;
            ribbon.RightToLeft = RightToLeft.Yes;
            Capture(ribbon, "simplified-rtl");
            foreach (var theme in new[] { RibbonBuiltInTheme.Office2007Blue, RibbonBuiltInTheme.Office2010Blue,
                         RibbonBuiltInTheme.Office2024Light })
            {
                ribbon.BuiltInTheme = theme;
                Require(window.EffectiveFrameAppearance == RibbonWindowFrameAppearance.Standard &&
                    window.FrameAppearance == RibbonWindowFrameAppearance.Luna && ribbon.DarkMode &&
                    ribbon.Theme.BackstageStyle == RibbonThemes.GetPalette(theme, true).BackstageStyle,
                    "Office frame fallback and Backstage style for " + theme);
                Capture(ribbon, theme.ToString());
            }
            ribbon.BuiltInTheme = luna;
            Require(window.EffectiveFrameAppearance == expectedFrame && ribbon.FileMenuMode == RibbonFileMenuMode.Backstage,
                "Restore frame and File preference");
            ribbon.FileMenu.ShowDropDown();
            Application.DoEvents();
            Require(notes.Visible && notes.Handle == handle && notes.Parent == parent && notes.Text == "Retained notes",
                "Page control survives close and theme changes");
            ribbon.IsBackstageOpen = false;

            plainBar.BuiltInTheme = luna;
            Capture(plainBar, "plain-form");
            plainBar.BuiltInTheme = null;
            Require(ReferenceEquals(plainBar.Theme, office), "Reset to application palette");
            File.WriteAllLines(Path.Combine(directory, "result.log"), [
                $"PASS: standalone RibbonForm and Form at {window.DeviceDpi} DPI. Runtime {typeof(RibbonControl).Assembly.Location}",
                "PASS: light palette, accent, caption, frame, both File routes, page identity, Office switches and Reset."
            ]);
            return 0;
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(directory, "failure.log"), ex.ToString());
            return 1;
        }

        void Capture(Control control, string name)
        {
            Application.DoEvents();
            using var image = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(image, control.ClientRectangle);
            image.Save(Path.Combine(directory, name + ".png"));
        }
    }

    private static RibbonControl Create(Form form)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new(-16000, -16000);
        form.ShowInTaskbar = false;
        form.Text = "Quarterly report";
        form.ClientSize = new Size(936, 528);
        var ribbon = new RibbonControl { AnimationLevel = RibbonAnimationLevel.None, DarkMode = true };
        var home = new RibbonTab { Text = "Home" };
        var group = new RibbonGroup { Text = "Document" };
        var save = new RibbonButtonItem { Text = "Save", Icon = RibbonStockIcons.Create("save"),
            SimplifiedPlacement = RibbonSimplifiedPlacement.Inline };
        group.Items.AddRange(save, new RibbonToggleItem { Text = "Read only", Checked = true,
            Icon = RibbonStockIcons.Create("lock-closed"), SimplifiedPlacement = RibbonSimplifiedPlacement.Inline },
            new RibbonTextBoxItem { Text = "Name", Value = "Quarterly report", SimplifiedPlacement = RibbonSimplifiedPlacement.Inline });
        home.Groups.Add(group);
        ribbon.Tabs.AddRange(home, new RibbonTab { Text = "Review" });
        ribbon.QuickAccessItems.Add(new RibbonQuickAccessReference { Source = save });
        ribbon.QuickAccessVisible = true;
        ribbon.FileMenu.Visible = true;
        ribbon.FileMenu.Items.Add(new RibbonButtonItem { Text = "Open" });
        ribbon.ApplicationMenu.DefaultPane.DropDownHeader = "Recent Documents";
        ribbon.ApplicationMenu.DefaultPane.Items.Add(new RibbonButtonItem { Text = "Quarterly report" });
        form.Controls.Add(ribbon);
        if (form is RibbonForm host) host.Ribbon = ribbon;
        form.Show();
        Application.DoEvents();
        return ribbon;
    }

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
}
