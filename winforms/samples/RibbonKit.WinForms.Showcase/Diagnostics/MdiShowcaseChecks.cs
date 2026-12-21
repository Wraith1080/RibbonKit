using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RibbonKit.WinForms.Showcase;

internal static class MdiShowcaseChecks
{
    internal static int Verify(string output)
    {
        Directory.CreateDirectory(output);
        try
        {
            using var owner = new MainForm(settingsDirectory: null);
            owner.Show();
            var mainRibbon = owner.Ribbon!;
            mainRibbon.AnimationLevel = RibbonAnimationLevel.Subtle;
            mainRibbon.TabContentAnimation = RibbonTabContentAnimation.SlideDown;
            var view = mainRibbon.Tabs.Single(tab => tab.Id == "tab.merging");
            mainRibbon.SelectedTab = view;
            var workspace = view.Groups.SelectMany(group => group.Items).Single(item => item.Id == "demo.mdi.workspace");
            Require(workspace.Icon is not null, "Showcase assigns the MDI Workspace command icon during startup");
            workspace.PerformClick();
            Application.DoEvents();
            using var form = owner.OwnedForms.OfType<MdiShowcaseForm>().Single();
            var ribbon = form.Ribbon!;
            Require(ribbon.AnimationLevel == mainRibbon.AnimationLevel && ribbon.TabContentAnimation == mainRibbon.TabContentAnimation,
                "MDI inherits Showcase motion preferences");
            var client = form.Controls.OfType<MdiClient>().Single();
            var notes = form.MdiChildren[0];
            var report = form.MdiChildren[1];
            var notesEditor = (TextBox)notes.Controls.Find("documentEditor", searchAllChildren: true).Single();
            var window = ribbon.Tabs.Single();
            VerifyWorkspace();
            Require(notes.WindowState == FormWindowState.Normal && report.WindowState == FormWindowState.Normal, "Initial tiling");
            var level = ribbon.AnimationLevel;
            ribbon.AnimationLevel = RibbonAnimationLevel.None;
            report.Activate();
            ribbon.AnimationLevel = level;
            notes.Activate();
            Require(ReferenceEquals(form.ActiveMdiChild, notes), "Document activation");
            bool animated = ribbon.IsAnimating;
            if (SystemParametersInfo(0x1042, 0, out bool motionEnabled, 0) && motionEnabled)
                Require(animated, "MDI document tab arrival animates");
            ribbon.AnimationLevel = RibbonAnimationLevel.None;
            VerifyScrollbarAlignment();
            VerifyMaximizedDocumentCycle();
            VerifyThemedChildFrame();
            VerifyCommandIcons();
            var notesTools = ribbon.GetPresentedTabs().Single(t => t.Text == "Notes Tools");
            Require(ribbon.GetPresentedGroups(window).Any(g => g.Text == "Notes"), "Child group contribution");
            ribbon.SelectedTab = notesTools;
            notesTools.Groups[0].Items[0].PerformClick();
            Require(notesEditor.Text.EndsWith("Notes updated"), "Child command routing");
            form.ActiveControl = ribbon;
            Application.DoEvents();
            Require(ribbon.GetPresentedTabs().Contains(notesTools), "Merge survives ribbon focus");
            report.Activate();
            VerifyCommandIcons();
            Require(ribbon.SelectedTab == window && ribbon.GetPresentedTabs().Select(t => t.Text).SequenceEqual(["Window", "Report Tools"]),
                "Switching drops the previous tab, preserves fallback and merges the active tab");
            var reference = form.OpenDocument("Reference");
            Require(ribbon.GetPresentedTabs().SequenceEqual([window]), "Active child without a source");
            reference.Close();
            Require(ribbon.GetPresentedTabs().Any(t => t.Text == "Report Tools"), "Closing restores the next active document's commands");
            notes.Activate();
            Require(ribbon.GetPresentedTabs().Contains(notesTools), "Switching back reuses the same source");
            notes.WindowState = FormWindowState.Maximized;
            Application.DoEvents();
            Require(notes.WindowState == FormWindowState.Maximized && form.WindowState == FormWindowState.Normal, "Independent maximization");
            VerifyChildIcon();
            ClickChildCaption(1);
            Require(notes.WindowState == FormWindowState.Normal && ribbon.GetPresentedTabs().Contains(notesTools), "Child caption restore retains document commands");
            notes.WindowState = FormWindowState.Maximized;
            ClickChildCaption(2);
            Require(notes.WindowState == FormWindowState.Minimized && form.WindowState == FormWindowState.Normal, "Child caption minimize");
            notes.WindowState = FormWindowState.Normal;
            notes.Activate();
            notes.WindowState = FormWindowState.Maximized;
            notesEditor.Focus();
            VerifyBackstage();
            Require(notesEditor.Focused, "Backstage returns focus to the active document editor");
            ribbon.Focus();
            VerifyBackstage();
            ribbon.AnimationLevel = RibbonAnimationLevel.Subtle;
            VerifyBackstage();
            ribbon.AnimationLevel = RibbonAnimationLevel.None;
            VerifyBackstage(whileOpen: report.Activate, expectedDocument: report);
            notes.Activate();
            notes.WindowState = FormWindowState.Maximized;
            form.Backdrop = RibbonWindowBackdrop.Mica;
            Application.DoEvents();
            var mica = form.EffectiveBackdrop;
            VerifyWorkspace();
            VerifyDocumentSurface(mica);
            VerifyBackstage();
            form.Backdrop = RibbonWindowBackdrop.None;
            form.FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero;
            foreach (var theme in new[] { RibbonBuiltInTheme.Office2010Blue, RibbonBuiltInTheme.Office2007Blue })
            {
                ribbon.BuiltInTheme = theme;
                var fileBounds = ribbon.ApplicationButtonBounds;
                VerifyChildIcon();
                VerifySolidAeroEdges(theme);
                VerifyBackstage(whileOpen: () =>
                {
                    VerifySolidAeroEdges(theme);
                    Require(fileBounds == ribbon.ApplicationButtonBounds, "Backstage keeps File aligned when the child caption hides");
                });
            }
            form.Backdrop = RibbonWindowBackdrop.Acrylic;
            form.ClientSize = new Size(800, 500);
            Application.DoEvents();
            var aero = form.EffectiveFrameAppearance;
            var acrylic = form.EffectiveBackdrop;
            Require(aero == RibbonWindowFrameAppearance.Office2010Aero, "Office 2007 Aero remains active with Acrylic requested");
            VerifyDocumentSurface(acrylic);
            VerifyWorkspace();
            foreach (int active in new[] { 0, 1, 0, 1 })
            {
                SendMessage(form.Handle, 0x86, active, 0); // WM_NCACTIVATE
                Require(GetMenu(form.Handle) == 0 && notes.WindowState == FormWindowState.Maximized, "Native activation leaves caption ownership with RibbonKit");
            }
            VerifyBackstage();
            notes.WindowState = FormWindowState.Normal;
            var original = notes.Bounds;
            form.LayoutMdi(MdiLayout.Cascade);
            Application.DoEvents();
            Require(notes.Bounds != original && notes.WindowState == FormWindowState.Normal, "Native restore and cascade");
            FormClosingEventHandler cancelClose = (_, e) => e.Cancel = true;
            notes.FormClosing += cancelClose;
            notes.Activate();
            notes.WindowState = FormWindowState.Maximized;
            ribbon.RightToLeft = RightToLeft.Yes;
            VerifyChildIcon();
            ClickChildCaption(0);
            Require(ReferenceEquals(form.ActiveMdiChild, notes) && ribbon.GetPresentedTabs().Contains(notesTools), "Cancelled child close retains its commands");
            notes.FormClosing -= cancelClose;
            ClickChildCaption(0);
            Require(notes.IsDisposed && !ribbon.GetPresentedTabs().Contains(notesTools), "RTL caption closes the active document only");
            report.Close();
            Require(form.MdiChildren.Length == 0 && form.ActiveMdiChild is null && ribbon.GetPresentedTabs().SequenceEqual([window]),
                "Closing all MDI children returns to host commands");
            File.WriteAllText(Path.Combine(output, "result.log"), $"PASS: Showcase startup, MDI merge, themed child frame and pressed buttons, minimized restore, trailing caption icon, Office 2007/2010 Solid Aero edge pixels, flush scrollbars, maximized document cycling and Backstage document retention at {form.DeviceDpi} DPI. Motion started: {animated}. Effective Mica: {mica}. Effective Acrylic: {acrylic}. Effective Aero: {aero}.");
            return 0;

            void VerifyCommandIcons()
            {
                foreach (var group in ribbon.GetPresentedTabs().SelectMany(ribbon.GetPresentedGroups))
                    foreach (var item in group.Items.SelectMany(item =>
                        item is RibbonDropDownItem menu ? menu.Items.Prepend(item) : [item]))
                        Require(item.Icon is RibbonSvgIcon, $"{item.Text} has an MDI command icon");
                Require(ribbon.Backstage.Items.Single().Icon is RibbonSvgIcon, "The MDI Info page has an icon");
            }

            void VerifyWorkspace()
            {
                Require(client.Top == ribbon.Bottom && client.Left == ribbon.Left && client.Right == ribbon.Right,
                    $"MDI workspace {client.Bounds} meets ribbon {ribbon.Bounds}");
                Require(form.DisplayRectangle.Contains(client.Bounds), "Workspace stays inside the form's display rectangle");
                if (!SystemInformation.HighContrast)
                    Require(client.BackColor != SystemColors.AppWorkspace && (GetWindowLong(client.Handle, -20) & 0x200) == 0,
                        "MDI workspace uses the palette without the native sunken edge");
                Require(GetMenu(form.Handle) == 0, "No native fallback menu in the custom frame");
            }

            void VerifyBackstage(Action? whileOpen = null, Form? expectedDocument = null)
            {
                var document = form.ActiveMdiChild;
                var documentState = document?.WindowState;
                ribbon.FileMenu.PerformClick();
                Application.DoEvents();
                Require(ribbon.IsBackstageOpen, "Backstage opens over native MDI");
                Point study = new(client.Left + client.Width / 2, client.Top + client.Height / 2);
                Require(form.GetChildAtPoint(study, GetChildAtPointSkip.Invisible) is { } front && !ReferenceEquals(front, client),
                    "Backstage is above the MDI client in z-order");
                Require(GetMenu(form.Handle) == 0, "The native MDI menu stays out of Backstage");
                whileOpen?.Invoke();
                if (expectedDocument is not null)
                {
                    document = expectedDocument;
                    documentState = expectedDocument.WindowState;
                }
                ribbon.FileMenu.CloseDropDown();
                var timeout = Stopwatch.StartNew();
                do
                {
                    Application.DoEvents();
                    if (!ribbon.IsBackstageOpen) break;
                    Thread.Sleep(10);
                }
                while (timeout.ElapsedMilliseconds < 1500);
                Require(!ribbon.IsBackstageOpen && ReferenceEquals(form.GetChildAtPoint(study, GetChildAtPointSkip.Invisible), client),
                    "Closing Backstage exposes the MDI client");
                Require(ReferenceEquals(form.ActiveMdiChild, document) && document?.WindowState == documentState,
                    $"Closing Backstage preserves the active document {document?.Text}, got {form.ActiveMdiChild?.Text}");
            }

            void VerifySolidAeroEdges(RibbonBuiltInTheme theme)
            {
                Application.DoEvents();
                Require(form.EffectiveBackdrop == RibbonWindowBackdrop.None &&
                    form.EffectiveFrameAppearance == RibbonWindowFrameAppearance.Office2010Aero, "Solid Aero is active");
                using var image = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
                using var graphics = Graphics.FromImage(image);
                nint dc = graphics.GetHdc();
                try { SendMessage(form.Handle, 0x317, dc, 0xC); } // WM_PRINT, client and background
                finally { graphics.ReleaseHdc(dc); }

                var frame = ribbon.Theme.AeroFrameAppearance!;
                var expected = theme == RibbonBuiltInTheme.Office2007Blue
                    ? ribbon.Theme.TitleBarBackgroundFill!.Value.End : frame.InactiveBackground.End;
                int inset = ribbon.Left;
                Require(inset >= 2, "The restored frame reserves side and bottom space");
                foreach (var point in new Point[]
                {
                    new(inset / 2, image.Height / 2),
                    new(image.Width - 1 - inset / 2, image.Height / 2),
                    new(image.Width / 2, image.Height - 1 - inset / 2)
                })
                {
                    var actual = image.GetPixel(point.X, point.Y);
                    Require(actual.ToArgb() == expected.ToArgb(), $"Solid Aero edge at {point} uses {expected}, got {actual}");
                }
            }

            void VerifyDocumentSurface(RibbonWindowBackdrop material)
            {
                if (material == RibbonWindowBackdrop.None) return;
                var content = notes.Controls.OfType<RibbonBackdropPanel>().Single();
                var foreground = ribbon.Theme.EditorForeground.IsEmpty ? ribbon.Theme.Foreground : ribbon.Theme.EditorForeground;
                Require(notesEditor.ForeColor == foreground && (GetWindowLong(content.Handle, -20) & 0x80000) != 0,
                    "Document editor is themed over an opaque native surface on " + material);
            }

            void VerifyScrollbarAlignment()
            {
                if (SystemInformation.HighContrast) return;
                int edge = (int)Math.Round(3 * notes.DeviceDpi / 96d);
                Require(GetWindowRect(notes.Handle, out var frame), "The restored child has native bounds");
                Require(GetWindowRect(notesEditor.Handle, out var editor), "The document editor has native bounds");
                var scrollbar = new ScrollbarInfo { Size = Marshal.SizeOf<ScrollbarInfo>() };
                Require(GetScrollBarInfo(notesEditor.Handle, -5, ref scrollbar), "The editor has a native vertical scrollbar");
                Require(scrollbar.Bounds.Right == editor.Right && editor.Right == frame.Right - edge &&
                    scrollbar.Bounds.Bottom == editor.Bottom && editor.Bottom == frame.Bottom - edge,
                    $"The scrollbar fills the editor and meets the two painted edges: scrollbar ({scrollbar.Bounds.Right}, {scrollbar.Bounds.Bottom}), " +
                    $"editor ({editor.Right}, {editor.Bottom}), frame ({frame.Right}, {frame.Bottom}), inset {edge}, " +
                    $"client {notes.ClientSize}, panel {notesEditor.Parent!.Bounds}, editor {notesEditor.Bounds}");
            }

            void VerifyMaximizedDocumentCycle()
            {
                var reportEditor = (TextBox)report.Controls.Find("documentEditor", searchAllChildren: true).Single();
                var previousNotesColor = notesEditor.BackColor;
                var previousReportColor = reportEditor.BackColor;
                var previousBackdrop = form.Backdrop;
                try
                {
                    notes.WindowState = FormWindowState.Maximized;
                    notesEditor.BackColor = Color.LightYellow;
                    reportEditor.BackColor = Color.LightCyan;
                    form.Activate();
                    notesEditor.Focus();
                    foreach (var material in new[] { RibbonWindowBackdrop.Mica, RibbonWindowBackdrop.Acrylic })
                    {
                        form.Backdrop = material;
                        if (form.EffectiveBackdrop != material) continue;
                        Application.DoEvents();
                        foreach (var (editor, reverse) in new[] { (reportEditor, false), (notesEditor, true), (reportEditor, true), (notesEditor, false) })
                        {
                            SendMessage(client.Handle, 0x224, 0, reverse ? 1 : 0); // WM_MDINEXT, the native MDI cycle command.
                            Require(ReferenceEquals(form.ActiveMdiChild, editor.FindForm()) && form.ActiveMdiChild.WindowState == FormWindowState.Maximized,
                                "The next or previous document takes over the maximized view");
                            DwmFlush();
                            Require(GetForegroundWindow() == form.Handle, "The document cycle check samples its visible workspace");
                            var area = client.RectangleToScreen(client.ClientRectangle);
                            using var image = new Bitmap(area.Width, area.Height);
                            using (var graphics = Graphics.FromImage(image))
                                graphics.CopyFromScreen(area.Location, Point.Empty, area.Size);
                            foreach (var point in new Point[] { new(area.Width * 3 / 4, area.Height / 2), new(area.Width / 2, area.Height - 12) })
                            {
                                var actual = image.GetPixel(point.X, point.Y);
                                if (actual.ToArgb() != editor.BackColor.ToArgb())
                                    image.Save(Path.Combine(output, "document-cycle.png"));
                                Require(actual.ToArgb() == editor.BackColor.ToArgb(),
                                    $"Cycling to {editor.FindForm()?.Text} immediately paints {point} with {material}: expected {editor.BackColor}, got {actual}");
                            }
                            Application.DoEvents();
                        }
                    }
                }
                finally
                {
                    form.Backdrop = previousBackdrop;
                    if (form.ActiveMdiChild is { } child) child.WindowState = FormWindowState.Normal;
                    form.LayoutMdi(MdiLayout.TileVertical);
                    notes.Activate();
                    notesEditor.BackColor = previousNotesColor;
                    reportEditor.BackColor = previousReportColor;
                }
            }

            void VerifyChildIcon()
            {
                var file = ribbon.ApplicationButtonBounds;
                int iconLaneWidth = (int)Math.Round(24 * ribbon.DeviceDpi / 96d);
                int buttonWidth = 3 * (int)Math.Round(28 * ribbon.DeviceDpi / 96d);
                int iconLeft = ribbon.RightToLeft == RightToLeft.Yes ? buttonWidth : ribbon.Width - buttonWidth - iconLaneWidth;
                var iconLane = new Rectangle(iconLeft, 0, iconLaneWidth, ribbon.Height);
                Require(!iconLane.IntersectsWith(file), "The child icon is grouped with the child window buttons");
                using var before = new Bitmap(ribbon.Width, ribbon.Height);
                using var after = new Bitmap(ribbon.Width, ribbon.Height);
                ribbon.DrawToBitmap(before, new Rectangle(Point.Empty, before.Size));
                var original = notes.Icon;
                try
                {
                    notes.Icon = SystemIcons.Warning;
                    ribbon.DrawToBitmap(after, new Rectangle(Point.Empty, after.Size));
                }
                finally { notes.Icon = original; }

                for (int y = iconLane.Top; y < iconLane.Bottom; y++)
                    for (int x = iconLane.Left; x < iconLane.Right; x++)
                        if (before.GetPixel(x, y) != after.GetPixel(x, y)) return;
                throw new InvalidOperationException("The maximized child's own icon paints beside its window buttons");
            }

            void VerifyThemedChildFrame()
            {
                if (SystemInformation.HighContrast) return;
                int S(int logical) => (int)Math.Round(logical * notes.DeviceDpi / 96d);
                int resizeEdge = S(3);
                Require(notes is RibbonMdiChildForm, "The restored native child opts into frame theming");
                Require(GetWindowRect(notes.Handle, out var frame), "The restored child has native frame bounds");
                int y = notes.PointToScreen(Point.Empty).Y - frame.Top - S(12);
                int x = notes.Width / 2;
                var original = ribbon.Theme;
                var originalBackdrop = form.Backdrop;
                try
                {
                    VerifyAccentOutlines();
                    VerifyStableCaptionLayout();
                    ribbon.Theme = RibbonThemes.Office2024Light with { Accent = Color.FromArgb(28, 138, 64) };
                    var active = ReadCaptionPixel(x, y);
                    Require(active.G > active.R + 70 && active.G > active.B + 50, $"Restored child caption uses its live parent theme, got {active}");
                    report.Activate();
                    var inactive = ReadCaptionPixel(x, y);
                    Require(active.ToArgb() != inactive.ToArgb(), "Inactive child caption uses its own appearance");
                    notes.Activate();
                    ribbon.Theme = RibbonThemes.Office2024Light with { Accent = Color.FromArgb(150, 34, 115) };
                    var recolored = ReadCaptionPixel(x, y);
                    Require(recolored.R > recolored.G + 70, "The same child repaints after the host palette changes");

                    var surfaceColor = Color.FromArgb(221, 229, 235);
                    var hoverColor = Color.FromArgb(60, 159, 195);
                    var pressedColor = Color.FromArgb(190, 46, 127);
                    ribbon.Theme = RibbonThemes.Office2024Light with
                    {
                        Surface = surfaceColor, Accent = Color.FromArgb(233, 242, 252), TitleBarForeground = Color.White,
                        CaptionButtonAppearance = new RibbonCaptionButtonAppearanceSettings
                        {
                            CloseHoverBackground = new(hoverColor), ClosePressedBackground = new(pressedColor)
                        }
                    };
                    foreach (var backdrop in new[] { RibbonWindowBackdrop.None, RibbonWindowBackdrop.Mica })
                    {
                        form.Backdrop = backdrop;
                        Application.DoEvents();
                        Require(GetWindowRect(notes.Handle, out frame), "Child bounds after changing the backdrop");
                        y = notes.PointToScreen(Point.Empty).Y - frame.Top - S(12);
                        using var image = CaptureFrame();
                        Require(image.GetPixel(resizeEdge, image.Height / 2).ToArgb() == Color.HotPink.ToArgb() &&
                            image.GetPixel(image.Width - resizeEdge - 1, image.Height / 2).ToArgb() == Color.HotPink.ToArgb() &&
                            image.GetPixel(image.Width / 2, image.Height - resizeEdge - 1).ToArgb() == Color.HotPink.ToArgb(),
                            "The document client meets the three painted edges");
                        Require(image.GetPixel(image.Width / 2, image.Height / 2).ToArgb() == Color.HotPink.ToArgb(),
                            "Frame painting does not touch the document client area");
                        var ink = new Rectangle(S(29), y - S(6), S(52), S(12));
                        Require(CountPixels(image, ink, c => c.R < 80 && c.G < 80 && c.B < 80) > 8,
                            $"Child title stays readable on its light fill with {backdrop} requested");
                        VerifyIdleCaptionButtons(frame, y, lightInk: false);
                        VerifyHoverLeavesOutlineAlone(frame, y, hoverColor);
                    }

                    VerifyMovingOutline();
                    var close = FindNativeButton(frame, 20, y);
                    var resize = PointAt(frame.Right - 2, (frame.Top + frame.Bottom) / 2);
                    Require(SendMessage(notes.Handle, 0x84, 0, resize) == 11, "The themed right edge remains natively resizable");
                    SendMessage(notes.Handle, 0xA1, 20, close);
                    using (var image = CaptureFrame())
                        Require(CountPixels(image, new(image.Width - S(44), y - S(8), S(40), S(16)),
                            c => c.ToArgb() == pressedColor.ToArgb()) > 12, "The close button paints the theme's pressed fill while held");
                    SendMessage(notes.Handle, 0x215, 0, 0); // WM_CAPTURECHANGED cancels the press.
                    notes.Capture = false;
                    SendMessage(notes.Handle, 0xA2, 20, close);
                    Application.DoEvents();
                    Require(!notes.IsDisposed, "Losing capture cancels the close");

                    ClickNativeButton(frame, 8, y);
                    Require(notes.WindowState == FormWindowState.Minimized, "The themed minimize button sends the native system command");
                    // Put the minimized child on a visible part of the workspace
                    // while the other document occupies its default icon slot.
                    Require(SetWindowPos(notes.Handle, 0, S(32), S(32), 0, 0, 0x11), "Position the minimized child over visible workspace"); // NOSIZE | NOACTIVATE
                    Application.DoEvents();
                    Require(GetWindowRect(notes.Handle, out var minimized), "Minimized child has a native window rectangle");
                    int mid = (minimized.Bottom - minimized.Top) / 2;
                    VerifyHoverLeavesOutlineAlone(minimized, mid, hoverColor);
                    var restore = FindNativeButton(minimized, 8, mid);
                    int restoreX = unchecked((short)restore) - minimized.Left;
                    using (var image = CaptureFrame())
                    {
                        int ink = CountPixels(image, new(restoreX - S(8), mid - S(4), S(16), S(2)),
                            c => c.R < 100 && c.G < 100 && c.B < 100);
                        Require(ink > 3, "The minimized Restore glyph and its hit target share the same position");
                    }
                    ClickNativeButton(minimized, 8, mid);
                    Require(notes.WindowState == FormWindowState.Normal, "The left caption button restores the minimized child");
                    int closeRequests = 0;
                    FormClosingEventHandler keepOpen = (_, e) => { closeRequests++; e.Cancel = true; };
                    notes.FormClosing += keepOpen;
                    try
                    {
                        Require(GetWindowRect(notes.Handle, out frame), "Restored frame after clicking Restore");
                        ClickNativeButton(frame, 20, notes.PointToScreen(Point.Empty).Y - frame.Top - S(12));
                        Require(closeRequests == 1 && !notes.IsDisposed, "The themed Close honors the native closing event");
                    }
                    finally { notes.FormClosing -= keepOpen; }
                }
                finally
                {
                    form.Backdrop = originalBackdrop;
                    ribbon.Theme = original;
                }

                Color ReadCaptionPixel(int column, int row)
                {
                    using var bitmap = CaptureFrame();
                    return bitmap.GetPixel(column, row);
                }

                void VerifyStableCaptionLayout()
                {
                    ribbon.Theme = RibbonThemes.Office2024Light with { Accent = Color.FromArgb(76, 217, 204) };
                    var icon = notes.Icon;
                    try
                    {
                        notes.Icon = SystemIcons.Error;
                        notes.Activate();
                        var originalContent = CaptureCaptionContent();
                        for (int i = 0; i < 3; i++)
                        {
                            report.Activate();
                            CheckCaptionContent(originalContent);
                            notes.Activate();
                            CheckCaptionContent(originalContent);
                        }

                        Require(GetWindowRect(notes.Handle, out var child), "Restored child has frame bounds");
                        int bottom = notes.PointToScreen(Point.Empty).Y - child.Top;
                        int center = (bottom + 1) / 2;
                        foreach (int button in new[] { 8, 9, 20 })
                        {
                            int screenX = unchecked((short)FindNativeButton(child, button, center));
                            var rows = Enumerable.Range(1, bottom - 1).Where(row =>
                                SendMessage(notes.Handle, 0x84, 0, PointAt(screenX, child.Top + row)) == button).ToArray();
                            Require(rows.Length >= (bottom - 1) * .8 &&
                                rows[0] - 1 == bottom - rows[^1] - 1,
                                $"Caption button {button} fills its taller slot with equal top and bottom padding");
                        }
                    }
                    finally { notes.Icon = icon; }

                    (Rectangle Icon, Rectangle Title) CaptureCaptionContent()
                    {
                        Application.DoEvents();
                        form.Activate();
                        DwmFlush();
                        Require(GetForegroundWindow() == form.Handle, "The caption position check samples its visible workspace");
                        Require(GetWindowRect(notes.Handle, out var bounds), "The child caption has visible bounds");
                        using var image = new Bitmap(S(30) + S(62), y + S(10) + 1);
                        using (var graphics = Graphics.FromImage(image))
                            graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, image.Size);
                        var iconArea = new Rectangle(0, 1, S(30), y + S(10));
                        var titleArea = new Rectangle(S(30), 1, S(62), y + S(10));
                        return (InkBounds(image, iconArea, c => c.R > 145 && c.G < 95 && c.B < 95),
                            InkBounds(image, titleArea, c => c.R < 125 && c.G < 125 && c.B < 125));
                    }

                    void CheckCaptionContent((Rectangle Icon, Rectangle Title) expected)
                    {
                        var content = CaptureCaptionContent();
                        Require(!content.Icon.IsEmpty && content.Icon == expected.Icon, "The caption icon stays present and stationary across activation");
                        Require(!content.Title.IsEmpty && Math.Abs(content.Title.Top - expected.Title.Top) <= 1 &&
                            Math.Abs(content.Title.Left - expected.Title.Left) <= 1, "The caption title stays present and stationary across activation");
                    }
                }

                void VerifyAccentOutlines()
                {
                    var accent = Color.FromArgb(148, 35, 123);
                    foreach (var theme in new[]
                    {
                        RibbonBuiltInTheme.Office2013Light, RibbonBuiltInTheme.Office2019Light, RibbonBuiltInTheme.Office2021Light,
                        RibbonBuiltInTheme.Office2024Light, RibbonBuiltInTheme.Office2024Flat
                    })
                    {
                        foreach (bool dark in new[] { false, true })
                        {
                            var palette = RibbonThemes.GetPalette(theme, dark, accent);
                            ribbon.Theme = palette;
                            bool square = theme is RibbonBuiltInTheme.Office2013Light or RibbonBuiltInTheme.Office2019Light or RibbonBuiltInTheme.Office2021Light;
                            if (square)
                            {
                                Require(GetWindowRgnBox(notes.Handle, out var region) == 2 && region.Left == 0 && region.Top == 0 &&
                                    region.Right == notes.Width && region.Bottom == notes.Height,
                                    $"{theme} (dark={dark}) covers the complete child rectangle");
                            }
                            else Require(notes.Region is null, $"{theme} releases the square child frame");
                            using var image = CaptureFrame();
                            int centerX = image.Width / 2, centerY = image.Height / 2;
                            int expected = palette.Accent.ToArgb();
                            Require(image.GetPixel(centerX, 0).ToArgb() == expected && image.GetPixel(centerX, y).ToArgb() == expected,
                                $"{theme} (dark={dark}) joins its accent outline to an accent caption");
                            Require(image.GetPixel(resizeEdge - 1, centerY).ToArgb() == expected &&
                                image.GetPixel(image.Width - resizeEdge, centerY).ToArgb() == expected &&
                                image.GetPixel(centerX, image.Height - resizeEdge).ToArgb() == expected,
                                $"{theme} (dark={dark}) uses the accent on all three DPI-scaled resize edges");
                            report.Activate();
                            using var inactive = CaptureFrame();
                            int shade = dark ? 64 : theme == RibbonBuiltInTheme.Office2021Light ? 212 : 230;
                            int gray = Color.FromArgb(shade, shade, shade).ToArgb();
                            Require(inactive.GetPixel(centerX, y).ToArgb() == gray &&
                                inactive.GetPixel(centerX, 0).ToArgb() == gray &&
                                inactive.GetPixel(resizeEdge - 1, centerY).ToArgb() == gray &&
                                inactive.GetPixel(image.Width - resizeEdge, centerY).ToArgb() == gray &&
                                inactive.GetPixel(centerX, image.Height - resizeEdge).ToArgb() == gray,
                                $"{theme} (dark={dark}) has a matching gray inactive caption and outline");
                            notes.Activate();
                        }
                    }

                    var preview = RibbonThemes.Office2024Light with { Accent = Color.FromArgb(18, 112, 91) };
                    ribbon.Theme = preview;
                    using var activeFrame = CaptureFrame();
                    int middle = activeFrame.Width / 2;
                    Require(activeFrame.GetPixel(middle, 0).ToArgb() == preview.Accent.ToArgb(), "The active outline follows the new accent");
                    Require(CountPixels(activeFrame, new(S(29), y - S(6), S(52), S(12)), IsLightInk) > 8,
                        "The active title uses readable light ink");
                    VerifyIdleCaptionButtons(frame, y, lightInk: true);
                    VerifyAccentButtonFeedback(frame, y);
                    owner.Activate();
                    Application.DoEvents();
                    Require(!form.ContainsFocus && ReadCaptionPixel(middle, y).ToArgb() == preview.Accent.ToArgb(),
                        "The selected document keeps its accent when the workspace loses focus");
                    form.Activate();
                    notes.Activate();
                    VerifyComposedChrome(preview.Accent);
                    VerifyComposedChrome(Color.FromArgb(230, 230, 230), active: false);
                    ribbon.Theme = RibbonThemes.Office2021Light;
                    VerifyComposedChrome(ribbon.Theme.Accent);
                    VerifyComposedChrome(Color.FromArgb(212, 212, 212), active: false);
                    foreach (var legacy in new[] { RibbonThemes.Office2007Blue, RibbonThemes.Office2010Blue })
                    {
                        ribbon.Theme = legacy;
                        VerifyComposedChrome();
                        VerifyComposedChrome(active: false);
                    }
                }

                void VerifyIdleCaptionButtons(NativeRectangle bounds, int row, bool lightInk)
                {
                    using var image = CaptureFrame();
                    foreach (int button in new[] { 8, 9, 20 })
                    {
                        var point = FindNativeButton(bounds, button, row);
                        Require(CountPixels(image, GlyphArea(bounds, point, row), lightInk ? IsLightInk : IsDarkInk) > 3,
                            $"Caption button {button} has readable {(lightInk ? "light" : "dark")} ink");
                    }
                }

                void VerifyAccentButtonFeedback(NativeRectangle bounds, int row)
                {
                    foreach (int button in new[] { 8, 9, 20 })
                    {
                        var point = FindNativeButton(bounds, button, row);
                        SendMessage(notes.Handle, 0xA0, button, point);
                        using (var hover = CaptureFrame())
                            Require(CountPixels(hover, GlyphArea(bounds, point, row), IsLightInk) > 3,
                                $"Caption button {button} retains readable ink on hover");
                        SendMessage(notes.Handle, 0xA1, button, point);
                        using (var pressed = CaptureFrame())
                            Require(CountPixels(pressed, GlyphArea(bounds, point, row), IsLightInk) > 3,
                                $"Caption button {button} retains readable ink when pressed");
                        SendMessage(notes.Handle, 0x215, 0, 0);
                        notes.Capture = false;
                    }
                }

                Rectangle GlyphArea(NativeRectangle bounds, nint position, int row) =>
                    new(unchecked((short)position) - bounds.Left - S(7), row - S(7), S(14), S(14));

                static bool IsLightInk(Color pixel) => pixel.R > 220 && pixel.G > 220 && pixel.B > 220;
                static bool IsDarkInk(Color pixel) => pixel.R < 80 && pixel.G < 80 && pixel.B < 80;

                void VerifyComposedChrome(Color? expectedColor = null, bool active = true)
                {
                    var originalBounds = notes.Bounds;
                    var otherBounds = report.Bounds;
                    var backdrop = form.Backdrop;
                    try
                    {
                        report.Bounds = new(client.ClientSize.Width - S(230), S(30), S(200), S(160));
                        notes.Bounds = new(S(36), S(30), S(300), S(160));
                        if (active) notes.Activate();
                        else report.Activate();
                        uint[]? solidColors = null;
                        foreach (var material in new[] { RibbonWindowBackdrop.None, RibbonWindowBackdrop.Mica, RibbonWindowBackdrop.Acrylic })
                        {
                            form.Backdrop = material;
                            notes.Location = new(notes.Left + S(12), notes.Top);
                            Application.DoEvents();
                            if (form.EffectiveBackdrop != material) continue;
                            form.Activate();
                            DwmFlush();
                            Require(GetForegroundWindow() == form.Handle, "MDI workspace owns the foreground for the composed outline check");
                            Require(GetWindowRect(notes.Handle, out var bounds), "Moved child has a visible frame");
                            int x = (bounds.Left + bounds.Right) / 2, y = (bounds.Top + bounds.Bottom) / 2;
                            int left = bounds.Left + resizeEdge - 1, right = bounds.Right - resizeEdge;
                            int contentTop = notes.PointToScreen(Point.Empty).Y;
                            int row = contentTop - S(12);
                            var points = new[]
                            {
                                new Point(x, bounds.Top),
                                new Point(x, row),
                                new Point(left, row),
                                new Point(right, row),
                                new Point(left, y),
                                new Point(right, y),
                                new Point(x, bounds.Bottom - resizeEdge)
                            };
                            var screen = GetDC(0);
                            Require(screen != 0, "Desktop has a composed device context");
                            try
                            {
                                var actual = points.Select(point => GetPixel(screen, point.X, point.Y)).ToArray();
                                if (expectedColor is { } color)
                                {
                                    Require(actual.All(pixel => pixel == ColorRef(color)),
                                        $"The moved {(active ? "active" : "inactive")} caption and outline share one color with {material}");
                                    if (ribbon.Theme.WindowCornerPreference == RibbonWindowCornerPreference.Square)
                                    {
                                        foreach (int column in new[] { bounds.Left, bounds.Right - 1 })
                                        foreach (int line in new[] { bounds.Top, bounds.Bottom - 1 })
                                            Require(GetPixel(screen, column, line) == ColorRef(color),
                                                $"The square child frame fills corner ({column}, {line}) with {material}");
                                    }
                                }
                                else
                                {
                                    Require(actual[1] == actual[2] && actual[1] == actual[3],
                                        $"The Office gradient continues through both title-bar edges with {material} " +
                                        $"(caption {actual[1]:X6}, left {actual[2]:X6}, right {actual[3]:X6})");
                                    uint captionEnd = GetPixel(screen, x, contentTop - 1);
                                    Require(actual[4] == actual[5] && actual[4] == actual[6] && SimilarColor(actual[4], captionEnd),
                                        $"The three lower frame edges carry the caption gradient's closing color with {material}");
                                }
                                solidColors ??= actual;
                                Require(solidColors.SequenceEqual(actual), $"The child caption and outline retain the Solid colors with {material}");
                            }
                            finally { ReleaseDC(0, screen); }
                        }
                    }
                    finally
                    {
                        notes.Bounds = originalBounds;
                        report.Bounds = otherBounds;
                        form.Backdrop = backdrop;
                        notes.Activate();
                        Application.DoEvents();
                    }
                }

                static bool SimilarColor(uint first, uint second) => new[] { 0, 8, 16 }.All(shift =>
                    Math.Abs((int)((first >> shift) & 255) - (int)((second >> shift) & 255)) <= 6);

                Bitmap CaptureFrame()
                {
                    Require(GetWindowRect(notes.Handle, out var bounds), "Child has a printable frame");
                    var bitmap = new Bitmap(bounds.Right - bounds.Left, bounds.Bottom - bounds.Top);
                    using var graphics = Graphics.FromImage(bitmap);
                    graphics.Clear(Color.HotPink);
                    nint dc = graphics.GetHdc();
                    try { SendMessage(notes.Handle, 0x317, dc, 2); } // WM_PRINT, PRF_NONCLIENT
                    finally { graphics.ReleaseHdc(dc); }
                    return bitmap;
                }

                void VerifyHoverLeavesOutlineAlone(NativeRectangle bounds, int captionRow, Color expectedHover)
                {
                    const uint marker = 0x00FF00FF;
                    int outlineColumn = (bounds.Right - bounds.Left) / 2;
                    SendMessage(notes.Handle, 0x2A2, 0, 0); // WM_NCMOUSELEAVE
                    var closePoint = FindNativeButton(bounds, 20, captionRow);
                    int insideButton = unchecked((short)closePoint) - bounds.Left - S(9);
                    var originalPixel = ReadOutlinePixel(outlineColumn, 0);
                    try
                    {
                        Require(WriteOutlinePixel(outlineColumn, 0, marker) == marker, "Probe can mark the visible outline");
                        SendMessage(notes.Handle, 0xA0, 20, closePoint); // WM_NCMOUSEMOVE
                        Require(ReadOutlinePixel(outlineColumn, 0) == marker,
                            $"Caption hover leaves the top outline alone while the child is {notes.WindowState}");
                        Require(ReadOutlinePixel(insideButton, captionRow) == ColorRef(expectedHover), "Caption hover updates the visible button");
                        SendMessage(notes.Handle, 0x2A2, 0, 0);
                        Require(ReadOutlinePixel(outlineColumn, 0) == marker, "Leaving the caption button also leaves the outline alone");
                    }
                    finally { WriteOutlinePixel(outlineColumn, 0, originalPixel); }
                }

                void VerifyMovingOutline()
                {
                    var originalBounds = notes.Bounds;
                    try
                    {
                        notes.Location = new(S(32), S(32));
                        Application.DoEvents();
                        using var expected = CaptureFrame();
                        int row = expected.Height / 2;
                        var outline = expected.GetPixel(0, row);
                        uint expectedPixel = ColorRef(outline);
                        for (int step = 1; step <= 8; step++)
                        {
                            notes.Location = new(S(32 + step * 3), S(32 + step));
                            Application.DoEvents();
                            Require(ReadOutlinePixel(0, row) == expectedPixel, $"Moving child keeps its themed outline at step {step}");
                        }
                    }
                    finally
                    {
                        notes.Bounds = originalBounds;
                        Application.DoEvents();
                    }
                }

                uint ReadOutlinePixel(int column, int row) => SampleOutlinePixel(column, row, null);
                uint WriteOutlinePixel(int column, int row, uint color) => SampleOutlinePixel(column, row, color);

                uint SampleOutlinePixel(int column, int row, uint? color)
                {
                    nint window = notes.Handle;
                    var dc = GetWindowDC(window);
                    Require(dc != 0, "Child has a live window DC");
                    try { return color is { } value ? SetPixel(dc, column, row, value) : GetPixel(dc, column, row); }
                    finally { ReleaseDC(window, dc); }
                }

                nint FindNativeButton(NativeRectangle bounds, int button, int row)
                {
                    var positions = new List<int>();
                    for (int column = bounds.Left; column < bounds.Right; column++)
                        if (SendMessage(notes.Handle, 0x84, 0, PointAt(column, bounds.Top + row)) == button)
                            positions.Add(column);
                    Require(positions.Count > 0, $"Native child has hit target {button} in {notes.WindowState}");
                    return PointAt(positions[positions.Count / 2], bounds.Top + row);
                }

                void ClickNativeButton(NativeRectangle bounds, int button, int row)
                {
                    var position = FindNativeButton(bounds, button, row);
                    SendMessage(notes.Handle, 0xA1, button, position);
                    var clientPoint = notes.PointToClient(new(unchecked((short)position), unchecked((short)(position >> 16))));
                    SendMessage(notes.Handle, 0x202, 0, PointAt(clientPoint.X, clientPoint.Y));
                    Application.DoEvents();
                }
            }

            void ClickChildCaption(int reversedIndex)
            {
                Application.DoEvents();
                int S(int logical) => (int)Math.Round(logical * form.DeviceDpi / 96d);
                int distance = S(28) * reversedIndex + S(14);
                int x = ribbon.RightToLeft == RightToLeft.Yes ? distance : ribbon.Width - distance;
                int y = S(46);
                nint point = (y << 16) | x;
                SendMessage(ribbon.Handle, 0x201, 1, point);
                SendMessage(ribbon.Handle, 0x202, 0, point);
                Application.DoEvents();
            }
        }
        catch (Exception error)
        {
            File.WriteAllText(Path.Combine(output, "result.log"), "FAIL: " + error);
            return 1;
        }
    }

    private static void Require(bool condition, string step)
    {
        if (!condition) throw new InvalidOperationException(step);
    }

    private static nint PointAt(int x, int y) => (nint)((uint)(ushort)x | ((uint)(ushort)y << 16));
    private static uint ColorRef(Color color) => (uint)(color.R | color.G << 8 | color.B << 16);

    private static int CountPixels(Bitmap image, Rectangle bounds, Func<Color, bool> matches)
    {
        int count = 0;
        for (int y = bounds.Top; y < bounds.Bottom; y++)
            for (int x = bounds.Left; x < bounds.Right; x++)
                if (matches(image.GetPixel(x, y))) count++;
        return count;
    }

    private static Rectangle InkBounds(Bitmap image, Rectangle area, Func<Color, bool> matches)
    {
        int left = area.Right, top = area.Bottom, right = area.Left, bottom = area.Top;
        for (int y = area.Top; y < area.Bottom; y++)
            for (int x = area.Left; x < area.Right; x++)
                if (matches(image.GetPixel(x, y)))
                {
                    left = Math.Min(left, x);
                    top = Math.Min(top, y);
                    right = Math.Max(right, x + 1);
                    bottom = Math.Max(bottom, y + 1);
                }
        return right > left && bottom > top ? Rectangle.FromLTRB(left, top, right, bottom) : Rectangle.Empty;
    }

    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);
    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint window, out NativeRectangle bounds);
    [DllImport("user32.dll")]
    private static extern int GetWindowRgnBox(nint window, out NativeRectangle bounds);
    [DllImport("user32.dll")]
    private static extern nint GetWindowDC(nint window);
    [DllImport("user32.dll")]
    private static extern nint GetDC(nint window);
    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();
    [DllImport("dwmapi.dll")]
    private static extern int DwmFlush();
    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint window, nint dc);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, int flags);
    [DllImport("gdi32.dll")]
    private static extern uint GetPixel(nint dc, int x, int y);
    [DllImport("gdi32.dll")]
    private static extern uint SetPixel(nint dc, int x, int y, uint color);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRectangle
    {
        internal int Left, Top, Right, Bottom;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct ScrollbarInfo
    {
        internal int Size;
        internal NativeRectangle Bounds;
        internal int LineButton, ThumbTop, ThumbBottom, Reserved;
        internal uint BarState, TopButtonState, TopTrackState, ThumbState, BottomTrackState, BottomButtonState;
    }
    [DllImport("user32.dll")]
    private static extern bool GetScrollBarInfo(nint window, int objectId, ref ScrollbarInfo info);
    [DllImport("user32.dll")]
    private static extern nint GetMenu(nint window);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    private static extern bool SystemParametersInfo(int action, int parameter, [MarshalAs(UnmanagedType.Bool)] out bool value, int flags);
}
