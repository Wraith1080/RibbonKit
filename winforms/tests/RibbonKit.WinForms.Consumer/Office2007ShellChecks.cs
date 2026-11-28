using System.Runtime.InteropServices;
using RibbonKit.WinForms;

namespace IndependentConsumer;

// Compiles unchanged in a package-only application and in the two sample check hosts.
internal static class Office2007ShellChecks
{
    internal static int Run(string directory, bool aero = false)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2); Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Directory.CreateDirectory(directory);
        try
        {
            using var form = new RibbonForm(); using var ribbon = new RibbonControl { BuiltInTheme = RibbonBuiltInTheme.Office2007Blue, AnimationLevel = RibbonAnimationLevel.None };
            var home = new RibbonTab { Text = "Home" }; var group = new RibbonGroup { Text = "Independent commands", CanResize = false };
            var button = new RibbonButtonItem { Text = "Save", Icon = RibbonStockIcons.Create("save"), SimplifiedPlacement = RibbonSimplifiedPlacement.Inline };
            var field = new RibbonTextBoxItem { Id = "retained-field", Text = "Name", Value = "Native selection", SimplifiedPlacement = RibbonSimplifiedPlacement.Inline };
            group.Items.AddRange(button, new RibbonToggleItem { Text = "Bold", Checked = true }, new RibbonSplitButtonItem { Text = "Paste" }, field);
            home.Groups.Add(group); ribbon.Tabs.Add(home); ribbon.Tabs.Add(new RibbonTab { Text = "Insert" });
            ribbon.QuickAccessItems.Add(new RibbonQuickAccessReference { Source = button }); ribbon.QuickAccessVisible = true;
            ribbon.FileMenu.Visible = true; ribbon.FileMenu.Items.Add(new RibbonButtonItem { Text = "Open" });
            using var pageField = new TextBox { Text = "Retained page", Dock = DockStyle.Fill };
            ribbon.Backstage.Items.Add(new RibbonBackstagePageItem { Text = "Info", Content = pageField });
            form.Controls.Add(ribbon); form.Ribbon = ribbon;
            if (!aero) PaintAtlas(directory);
            VerifyCore(form, ribbon, directory, "independent", aero);
            var native = Descendants(ribbon).OfType<TextBox>().Single(c => c.Name == field.Id);
            native.Select(2, 4); var handle = native.Handle; var parent = native.Parent;
            foreach (var theme in new[] { RibbonThemes.Office2024Light, RibbonThemes.Office2007Blue, RibbonThemes.Office2010Blue, RibbonThemes.Office2007Blue })
            {
                ribbon.Theme = theme; Application.DoEvents();
                Require(native.Handle == handle && ReferenceEquals(parent, native.Parent) && native.Text == field.Value && native.SelectionStart == 2 && native.SelectionLength == 4, "Preset changes retain native ribbon editor HWND/parent/text/selection");
            }
            File.AppendAllText(Path.Combine(directory, "result.log"), "PASS: independent package-only model; native ribbon editor retained across four preset changes.\n");
            return 0;
        }
        catch (Exception error) { File.WriteAllText(Path.Combine(directory, "failure.log"), error.ToString()); return 1; }
    }

    internal static void VerifySample(RibbonForm form, RibbonControl ribbon, string directory, string name, bool aero = false)
    {
        Directory.CreateDirectory(directory);
        var items = ribbon.Tabs.SelectMany(t => t.Groups).SelectMany(g => g.Items).ToArray();
        var themes = items.OfType<RibbonGalleryItem>().Single(g => g.Items.Any(i => i.Text == "Office 2007 Blue"));
        var tile = themes.Items.Single(i => i.Text == "Office 2007 Blue");
        if (aero)
        {
            VerifyCore(form, ribbon, directory, name, aero: true, verifyAeroChoices: VerifyAeroChoices);
            return;
        }
        var accents = items.OfType<RibbonGalleryItem>().Single(g => g.Text == "Accent colors");
        var title = items.OfType<RibbonToggleItem>().Single(i => i.Text == "Color title bar");
        if (title.Checked) title.PerformClick();
        var route = ribbon.FileMenuMode; var frame = form.FrameAppearance; var backdrop = form.Backdrop;
        var application = ribbon.Theme with { Accent = Color.DarkViolet }; ribbon.Theme = application;
        tile.PerformClick(); Require(ReferenceEquals(ribbon.Theme, RibbonThemes.Office2007Blue) && ReferenceEquals(themes.SelectedItem, tile), "Authored 2007 tile applies shared preset");
        Require(route == ribbon.FileMenuMode && frame == form.FrameAppearance && backdrop == form.Backdrop, "Family selection preserves File route/frame/material preferences");
        foreach (var color in new[] { "Purple", "Teal" })
        {
            accents.Items.Single(i => i.Text == color).PerformClick();
            Require(ReferenceEquals(themes.SelectedItem, tile) && ribbon.Theme.Hover == RibbonThemes.Office2007Blue.Hover && ribbon.Theme.Pressed == RibbonThemes.Office2007Blue.Pressed, "Accent retains selected family and gold states");
            title.PerformClick(); Require(title.Checked && form.TitleBarColor.IsEmpty && ribbon.Theme.TitleBarForeground == Color.White, "Colored caption uses shared recipe and white ink");
            Require(ribbon.Theme.TitleBarBackgroundFill == ribbon.Theme.IdentityAccent!.CreateCaptionFill(ribbon.Theme.Accent), "Caption uses shared identity ramp");
            title.PerformClick(); Require(!title.Checked && ribbon.Theme.TitleBarBackgroundFill == RibbonThemes.Office2007Blue.TitleBarBackgroundFill, "Title Reset restores neutral valley independently");
        }
        accents.Items.Single(i => i.Text == "Default").PerformClick(); Require(ribbon.BuiltInTheme == RibbonBuiltInTheme.Office2007Blue, "Accent Reset restores built-in ownership");
        themes.Items.Single(i => i.Text == "Application theme").PerformClick(); Require(ReferenceEquals(application, ribbon.Theme), "Gallery Application Reset");
        tile.PerformClick(); VerifyCore(form, ribbon, directory, name);
        File.AppendAllText(Path.Combine(directory, "result.log"), "PASS: actual authored theme/accent/title actions, family selection and independent Reset; frame/material/File preferences preserved.\n");

        void VerifyAeroChoices()
        {
            tile.PerformClick();
            var frameToggle = items.OfType<RibbonToggleItem>().Single(i => i.Text == "Aero frame");
            var titleToggle = items.OfType<RibbonToggleItem>().Single(i => i.Text == "Color title bar");
            var backdropMenu = items.OfType<RibbonDropDownItem>().SingleOrDefault(i => i.Text == "Backdrop");
            var acrylicToggle = items.OfType<RibbonToggleItem>().SingleOrDefault(i => i.Text == "Acrylic backdrop");
            Require(frameToggle.Enabled && !frameToggle.Checked && form.FrameAppearance == RibbonWindowFrameAppearance.Standard,
                "The 2007 preset enables the Aero control and starts in its standard frame");
            foreach (var backdrop in Enum.GetValues<RibbonWindowBackdrop>())
            {
                if (backdropMenu is not null)
                    backdropMenu.Items.Single(i => i.Text == (backdrop == RibbonWindowBackdrop.None ? "Solid" : backdrop.ToString())).PerformClick();
                else if (backdrop is RibbonWindowBackdrop.Acrylic && acrylicToggle is not null)
                    acrylicToggle.PerformClick();
                else
                    form.Backdrop = backdrop;
                Require(form.Backdrop == backdrop && !frameToggle.Checked, "Selecting a backdrop leaves the frame choice independent");
                var fileRoute = backdrop == RibbonWindowBackdrop.Mica ? RibbonFileMenuMode.CommandMenu : RibbonFileMenuMode.Backstage;
                ribbon.FileMenuMode = fileRoute;
                frameToggle.PerformClick();
                Require(frameToggle.Checked && form.FrameAppearance == RibbonWindowFrameAppearance.Office2010Aero, "The authored Aero action selects the shared frame");
                foreach (var theme in new[] { "Office 2024 Light", "Office 2010 Blue", "Office 2007 Blue" })
                {
                    themes.Items.Single(i => i.Text == theme).PerformClick();
                    bool eligible = theme != "Office 2024 Light";
                    Require(frameToggle.Enabled == eligible && frameToggle.Checked && form.FrameAppearance == RibbonWindowFrameAppearance.Office2010Aero
                        && form.Backdrop == backdrop && ribbon.FileMenuMode == fileRoute, "Theme switching retains requested frame, material and File route");
                    var effective = eligible && !SystemInformation.HighContrast ? RibbonWindowFrameAppearance.Office2010Aero : RibbonWindowFrameAppearance.Standard;
                    Require(form.EffectiveFrameAppearance == effective, $"{theme} resolves the expected effective frame ({effective})");
                }
                titleToggle.PerformClick();
                Require(titleToggle.Checked && form.AeroFrameTint.ToArgb() == ribbon.Theme.Accent.ToArgb(), "Color title bar applies the accent as the Aero tint");
                titleToggle.PerformClick();
                Require(!titleToggle.Checked && form.AeroFrameTint.IsEmpty, "Color title bar Reset restores the theme tint");
                frameToggle.PerformClick();
                Require(!frameToggle.Checked && form.FrameAppearance == RibbonWindowFrameAppearance.Standard
                    && form.Backdrop == backdrop && ribbon.FileMenuMode == fileRoute, "Turning off Aero preserves backdrop and File route");
            }
            form.Backdrop = RibbonWindowBackdrop.None;
            File.AppendAllText(Path.Combine(directory, "result.log"),
                "PASS: authored theme, Aero and Color title bar actions preserve independent frame, backdrop and File preferences across three themes.\n");
        }
    }

    private static void VerifyCore(RibbonForm form, RibbonControl ribbon, string directory, string name, bool aero = false, Action? verifyAeroChoices = null)
    {
        form.StartPosition = FormStartPosition.Manual; form.Bounds = new(-16000, -16000, 1200, 740); form.ShowInTaskbar = false;
        ribbon.AnimationLevel = RibbonAnimationLevel.None; ribbon.QuickAccessVisible = true;
        form.Show(); Application.DoEvents();
        if (aero)
        {
            verifyAeroChoices?.Invoke();
            form.FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero;
            foreach (var requested in new[] { RibbonWindowBackdrop.Mica, RibbonWindowBackdrop.Acrylic })
            {
                form.Backdrop = requested;
                var applied = form.EffectiveBackdrop;
                Require(form.Backdrop == requested && (applied == requested || applied == RibbonWindowBackdrop.None),
                    "Aero and native material are independent requests");
                File.AppendAllText(Path.Combine(directory, "result.log"), $"PASS: {name}; native backdrop requested {requested}, effective {applied}.\n");
            }
            form.Backdrop = RibbonWindowBackdrop.None;
            form.FrameAppearance = RibbonWindowFrameAppearance.Standard;
            VerifyWindowTransitions(form, ribbon, directory, name, aero: true);
            form.Hide();
            return;
        }
        var tabs = ribbon.Tabs.ToArray(); var commands = tabs.SelectMany(t => t.Groups).SelectMany(g => g.Items).ToArray();
        ribbon.SelectedTab = tabs[0];
        int scopes = 0;
        foreach (var mode in Enum.GetValues<RibbonLayoutMode>()) foreach (var density in Enum.GetValues<RibbonDensity>()) foreach (var position in Enum.GetValues<RibbonQuickAccessPosition>())
        {
            ribbon.LayoutMode = mode; ribbon.Density = density; ribbon.QuickAccessPosition = position; Application.DoEvents();
            Require(ribbon.EffectiveApplicationButtonShape == RibbonApplicationButtonShape.Orb && !ribbon.ApplicationButtonBounds.IsEmpty, "2007 Orb has a measured footprint");
            Require(ribbon.Tabs.SequenceEqual(tabs) && tabs.SelectMany(t => t.Groups).SelectMany(g => g.Items).SequenceEqual(commands), "Layout/density/placement retain authored models");
            Capture(ribbon, Path.Combine(directory, $"{name}-{mode}-{density}-{position}.png")); scopes++;
        }
        ribbon.LayoutMode = RibbonLayoutMode.Classic; ribbon.Density = RibbonDensity.Compact; ribbon.QuickAccessPosition = RibbonQuickAccessPosition.TitleBar;
        ribbon.ApplicationButtonShape = RibbonApplicationButtonShape.Rectangular; Application.DoEvents();
        Require(ribbon.EffectiveApplicationButtonShape == RibbonApplicationButtonShape.Rectangular, "Explicit rectangular shape wins");
        Capture(ribbon, Path.Combine(directory, name + "-rectangular.png"));
        System.ComponentModel.TypeDescriptor.GetProperties(ribbon)[nameof(ribbon.ApplicationButtonShape)]!.ResetValue(ribbon);
        Require(ribbon.EffectiveApplicationButtonShape == RibbonApplicationButtonShape.Orb, "Shape Reset resumes the preset Orb");
        var route = ribbon.FileMenuMode;
        foreach (var fileRoute in Enum.GetValues<RibbonFileMenuMode>())
        {
            ribbon.FileMenuMode = fileRoute; ribbon.FileMenu.PerformClick();
            Require(ribbon.FileMenu.IsDropDownOpen, "Existing File route opens with Orb");
            ribbon.FileMenu.CloseDropDown(); Application.DoEvents();
        }
        ribbon.FileMenuMode = route;
        VerifyWindowTransitions(form, ribbon, directory, name);
        File.AppendAllText(Path.Combine(directory, "result.log"), $"PASS: {name}; {scopes} native scopes at {ribbon.DeviceDpi} DPI; Classic/Simplified, Compact/Touch, all QAT placements, models retained, shape override/Reset, both File routes.\nLIMIT: offscreen print/native evidence; live normal-ribbon review, actual VS, physical input and mixed-monitor acceptance remain separate.\n");
        form.Hide();
    }

    private static void VerifyWindowTransitions(RibbonForm form, RibbonControl ribbon, string directory, string name, bool aero = false)
    {
        var originalBounds = form.Bounds;
        var originalState = form.WindowState;
        var originalOpacity = form.Opacity;
        var originalRoute = ribbon.FileMenuMode;
        var originalFrame = form.FrameAppearance;
        var originalBackdrop = form.Backdrop;
        var originalLayout = ribbon.LayoutMode;
        var originalDensity = ribbon.Density;
        var originalTab = ribbon.SelectedTab;
        nint formHandle = form.Handle, ribbonHandle = ribbon.Handle;
        int S(int value) => (int)Math.Round(value * ribbon.DeviceDpi / 96d);
        try
        {
            form.FrameAppearance = aero ? RibbonWindowFrameAppearance.Office2010Aero : RibbonWindowFrameAppearance.Standard;
            form.Backdrop = RibbonWindowBackdrop.None;
            form.WindowState = FormWindowState.Normal;
            // The standard frame maximizes to the real work area. Keep the
            // verification host invisible while it exercises that native path.
            form.Opacity = 0;
            var workArea = Screen.FromHandle(formHandle).WorkingArea;
            var normalBounds = new Rectangle(-16000, -16000, Math.Min(S(940), workArea.Width * 3 / 4),
                Math.Min(S(570), workArea.Height * 3 / 4));
            form.Bounds = normalBounds;
            Application.DoEvents();
            var restoredSize = form.ClientSize;
            if (aero)
            {
                var effective = SystemInformation.HighContrast ? RibbonWindowFrameAppearance.Standard : RibbonWindowFrameAppearance.Office2010Aero;
                Require(form.EffectiveFrameAppearance == effective, "Office 2007 supports the shared Aero frame with high-contrast fallback");
                Require(form.EffectiveWindowCornerPreference == RibbonWindowCornerPreference.Rounded && form.Region is null,
                    "The palette retains native rounded-corner preference and an unclipped HWND");
                VerifyResizeHitTargets(form);
                form.Backdrop = RibbonWindowBackdrop.Acrylic;
                Require(form.Backdrop == RibbonWindowBackdrop.Acrylic && form.EffectiveBackdrop == RibbonWindowBackdrop.None,
                    "An ineligible layered window retains Acrylic preference with solid fallback");
                form.Backdrop = RibbonWindowBackdrop.None;
            }
            foreach (var (mode, density) in new[]
            {
                (RibbonLayoutMode.Classic, RibbonDensity.Compact),
                (RibbonLayoutMode.Simplified, RibbonDensity.Touch)
            })
            {
                ribbon.LayoutMode = mode; ribbon.Density = density;
                ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
                ribbon.FileMenu.PerformClick(); Application.DoEvents();
                Require(ribbon.IsBackstageOpen, "The normal window opens its Backstage route");
                var page = ribbon.Backstage.SelectedPage?.Content ?? throw new InvalidOperationException("A native Backstage page is required");
                var field = Descendants(page).Prepend(page).OfType<TextBox>().First();
                string text = field.Text;
                field.Select(1, Math.Min(3, Math.Max(0, text.Length - 1)));
                var selection = (field.SelectionStart, field.SelectionLength);
                var parent = page.Parent;
                nint pageHandle = page.Handle, fieldHandle = field.Handle;
                var surface = page;
                while (surface.Parent is { } ancestor && !ReferenceEquals(ancestor, form)) surface = ancestor;
                Require(ReferenceEquals(surface.Parent, form), "The Backstage surface is attached to the host");

                void VerifyOpenPage()
                {
                    Require(ribbon.IsBackstageOpen && ReferenceEquals(ribbon.Backstage.SelectedPage?.Content, page), "Window state retains the open page");
                    Require(page.Handle == pageHandle && ReferenceEquals(page.Parent, parent), "Window state retains the page HWND and parent");
                    Require(field.Handle == fieldHandle && field.Text == text && selection == (field.SelectionStart, field.SelectionLength),
                        "Window state retains the native editor HWND, text and selection");
                    int inset = aero && !SystemInformation.HighContrast && !IsZoomed(formHandle) ? S(6) : 0;
                    Require(ribbon.Left == inset && ribbon.Right == form.ClientSize.Width - inset, "Ribbon tracks the restored or maximized frame width");
                    Require(surface.Left == inset && surface.Right == form.ClientSize.Width - inset && surface.Bottom == form.ClientSize.Height - inset,
                        "Office 2007 Backstage tracks the restored or maximized content area");
                    var orb = ribbon.ApplicationButtonBounds;
                    Require(!orb.IsEmpty && ribbon.ClientRectangle.Contains(orb), "The Orb retains a valid ribbon target");
                }

                // Native window placement restores outer bounds. Resizing through
                // ClientSize also runs WinForms' standard caption-size correction.
                form.Size = new(Math.Min(S(480), normalBounds.Width * 3 / 4), Math.Min(S(375), normalBounds.Height * 3 / 4));
                Application.DoEvents(); VerifyOpenPage();
                Require(form.ClientSize.Width < restoredSize.Width, "Resize narrows the actual client extent");
                form.Bounds = normalBounds; Application.DoEvents(); VerifyOpenPage();
                if (aero) SendMessage(formHandle, 0x112, 0xF030, 0); // WM_SYSCOMMAND / SC_MAXIMIZE
                else form.WindowState = FormWindowState.Maximized;
                Application.DoEvents();
                Require(form.WindowState == FormWindowState.Maximized && IsZoomed(formHandle), "The native window entered maximized state");
                Require(form.ClientSize.Width > restoredSize.Width, "Maximize changed the actual client extent");
                VerifyOpenPage();
                ribbon.FileMenu.CloseDropDown(); Application.DoEvents();
                Require(!ribbon.IsBackstageOpen, "Backstage closes while maximized");
                Capture(ribbon, Path.Combine(directory, $"{name}-{mode}-{density}-maximized.png"));
                ribbon.FileMenuMode = RibbonFileMenuMode.CommandMenu;
                ribbon.FileMenu.PerformClick();
                Require(ribbon.FileMenu.IsDropDownOpen && !ribbon.IsBackstageOpen, "The Application Menu route works while maximized");
                ribbon.FileMenu.CloseDropDown(); Application.DoEvents();

                // Restore with Backstage open again to exercise the reverse resize.
                ribbon.FileMenuMode = RibbonFileMenuMode.Backstage;
                ribbon.FileMenu.PerformClick(); Application.DoEvents(); VerifyOpenPage();
                if (aero) SendMessage(formHandle, 0x112, 0xF120, 0); // SC_RESTORE
                else form.WindowState = FormWindowState.Normal;
                Application.DoEvents();
                Require(!IsZoomed(formHandle) && form.Bounds == normalBounds && form.ClientSize == restoredSize,
                    $"Restore reinstates the normal window and client extents (actual {form.Bounds}, {form.ClientSize})");
                VerifyOpenPage();
                ribbon.FileMenu.CloseDropDown(); Application.DoEvents();
                Require(!ribbon.IsBackstageOpen && form.Handle == formHandle && ribbon.Handle == ribbonHandle &&
                    ReferenceEquals(ribbon.SelectedTab, originalTab), "The composed routes retain the host, ribbon and selected tab");
                Capture(ribbon, Path.Combine(directory, $"{name}-{mode}-{density}-restored.png"));
            }
            var scope = aero ? "Aero coverage with all eight native resize hit targets and Solid fallback" : "standard client coverage";
            File.AppendAllText(Path.Combine(directory, "result.log"),
                $"PASS: {name}; native narrow/wide resize and maximize/restore in Classic Compact and Simplified Touch at {form.DeviceDpi} DPI. Both File routes, retained page/editor and {scope}.\n");
        }
        finally
        {
            ribbon.FileMenu.CloseDropDown(); ribbon.IsBackstageOpen = false;
            form.WindowState = FormWindowState.Normal;
            form.Bounds = originalBounds; form.Opacity = originalOpacity;
            form.FrameAppearance = originalFrame; form.Backdrop = originalBackdrop; form.WindowState = originalState;
            ribbon.FileMenuMode = originalRoute; ribbon.LayoutMode = originalLayout; ribbon.Density = originalDensity;
        }
    }

    private static void VerifyResizeHitTargets(RibbonForm form)
    {
        int right = form.ClientSize.Width - 1, bottom = form.ClientSize.Height - 1;
        (int X, int Y, int Hit)[] targets =
        [
            (0, bottom / 2, 10), (right, bottom / 2, 11), (right / 2, 0, 12),
            (0, 0, 13), (right, 0, 14), (right / 2, bottom, 15),
            (0, bottom, 16), (right, bottom, 17)
        ];
        foreach (var (x, y, expected) in targets)
        {
            var point = form.PointToScreen(new(x, y));
            nint packedPoint = (point.X & 0xffff) | (point.Y << 16);
            nint hit = SendMessage(form.Handle, 0x84, 0, packedPoint); // WM_NCHITTEST
            Require(hit == expected, $"Native resize hit target at ({x}, {y}) returned {hit}, expected {expected}");
        }
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, uint message, nint parameter, nint flags);
    [DllImport("user32.dll")]
    private static extern bool IsZoomed(nint window);
    private static void Capture(RibbonControl ribbon, string path) { using var image = new Bitmap(ribbon.Width, ribbon.Height); ribbon.DrawToBitmap(image, new(Point.Empty, image.Size)); image.Save(path); }
    private static void PaintAtlas(string directory)
    {
        foreach (int dpi in new[] { 96, 120, 144, 192 }) foreach (bool office in new[] { false, true })
        {
            int S(int n) => (int)Math.Round(n * dpi / 96d);
            using RibbonRenderer painter = office ? new RibbonOffice2024Renderer() : new RibbonRenderer();
            using var image = new Bitmap(S(740), S(190)); using var g = Graphics.FromImage(image); g.Clear(Color.White);
            var t = RibbonThemes.Office2007Blue;
            var c = new RibbonPaintContext(g, new(S(4), S(40), S(732), S(146)), t, Control.DefaultFont, dpi)
            { HeaderBodyConnectionBounds = new(S(71), S(40), S(98), S(1)) };
            painter.DrawBody(c);
            using var group = new RibbonGroup { Text = "Framed group" };
            var frame = new Rectangle(S(10), S(45), S(170), S(134));
            painter.DrawGroup(c with { Bounds = frame, GroupFrameBounds = frame, GroupCaptionBounds = new(frame.Left, frame.Bottom - S(24), frame.Width, S(24)) }, group, false);
            using var button = new RibbonToggleItem { Text = "" };
            for (int i = 0; i < 4; i++)
            {
                button.Checked = i >= 2;
                painter.DrawItem(c with { Bounds = new(S(190 + i * 85), S(55), S(75), S(100)), Hot = i is 0 or 3, Pressed = i == 1 }, button, RibbonItemSize.Large, false);
            }
            using var file = new RibbonDropDownItem { Text = "" };
            for (int i = 0; i < 3; i++) painter.DrawFileButton(c with { Bounds = new(S(550 + i * 60), S(60), S(46), S(46)), Hot = i == 1, Pressed = i == 2 }, file);
            using var tab = new RibbonTab { Text = "Selected" };
            painter.DrawTab(c with { Bounds = new(S(70), S(10), S(100), S(30)), HeaderBodyConnectionBounds = new(S(71), S(40), S(98), S(1)) }, tab, true);
            image.Save(Path.Combine(directory, $"paint-{office}-{dpi}.png"));
        }
    }
    private static IEnumerable<Control> Descendants(Control root) { foreach (Control child in root.Controls) { yield return child; foreach (var c in Descendants(child)) yield return c; } }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
