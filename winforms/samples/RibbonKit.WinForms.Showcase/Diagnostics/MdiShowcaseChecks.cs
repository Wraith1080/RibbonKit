using System.Runtime.InteropServices;

namespace RibbonKit.WinForms.Showcase;

internal static class MdiShowcaseChecks
{
    internal static int Verify(string output)
    {
        Directory.CreateDirectory(output);
        try
        {
            using var form = new MdiShowcaseForm();
            form.Show();
            Application.DoEvents();
            var ribbon = form.Ribbon!;
            ribbon.AnimationLevel = RibbonAnimationLevel.None;
            var client = form.Controls.OfType<MdiClient>().Single();
            var notes = form.MdiChildren[0];
            var report = form.MdiChildren[1];
            var window = ribbon.Tabs.Single();
            VerifyWorkspace();
            Require(notes.WindowState == FormWindowState.Normal && report.WindowState == FormWindowState.Normal, "Initial tiling");
            notes.Activate();
            Require(ReferenceEquals(form.ActiveMdiChild, notes), "Document activation");
            var notesTools = ribbon.GetPresentedTabs().Single(t => t.Text == "Notes Tools");
            Require(ribbon.GetPresentedGroups(window).Any(g => g.Text == "Notes"), "Child group contribution");
            ribbon.SelectedTab = notesTools;
            var notesEditor = notes.Controls.OfType<TextBox>().Single();
            notesTools.Groups[0].Items[0].PerformClick();
            Require(notesEditor.Text.EndsWith("Notes updated"), "Child command routing");
            form.ActiveControl = ribbon;
            Application.DoEvents();
            Require(ribbon.GetPresentedTabs().Contains(notesTools), "Merge survives ribbon focus");
            report.Activate();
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
            ClickChildCaption(1);
            Require(notes.WindowState == FormWindowState.Normal && ribbon.GetPresentedTabs().Contains(notesTools), "Child caption restore retains document commands");
            notes.WindowState = FormWindowState.Maximized;
            ClickChildCaption(2);
            Require(notes.WindowState == FormWindowState.Minimized && form.WindowState == FormWindowState.Normal, "Child caption minimize");
            notes.WindowState = FormWindowState.Normal;
            notes.Activate();
            notes.WindowState = FormWindowState.Maximized;
            VerifyBackstage();
            form.Backdrop = RibbonWindowBackdrop.Mica;
            Application.DoEvents();
            var mica = form.EffectiveBackdrop;
            VerifyWorkspace();
            VerifyBackstage();
            form.Backdrop = RibbonWindowBackdrop.None;
            ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2007Blue;
            form.FrameAppearance = RibbonWindowFrameAppearance.Office2010Aero;
            form.ClientSize = new Size(800, 500);
            Application.DoEvents();
            var aero = form.EffectiveFrameAppearance;
            VerifyWorkspace();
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
            ClickChildCaption(0);
            Require(ReferenceEquals(form.ActiveMdiChild, notes) && ribbon.GetPresentedTabs().Contains(notesTools), "Cancelled child close retains its commands");
            notes.FormClosing -= cancelClose;
            ClickChildCaption(0);
            Require(notes.IsDisposed && !ribbon.GetPresentedTabs().Contains(notesTools), "RTL caption closes the active document only");
            report.Close();
            Require(form.MdiChildren.Length == 0 && form.ActiveMdiChild is null && ribbon.GetPresentedTabs().SequenceEqual([window]),
                "Closing all MDI children returns to host commands");
            File.WriteAllText(Path.Combine(output, "result.log"), $"PASS: Showcase native MDI, document tab and group merging, caption commands and Backstage at {form.DeviceDpi} DPI. Effective Mica: {mica}. Effective Aero: {aero}.");
            return 0;

            void VerifyWorkspace()
            {
                Require(client.Top == ribbon.Bottom && client.Left == ribbon.Left && client.Right == ribbon.Right,
                    $"MDI workspace {client.Bounds} meets ribbon {ribbon.Bounds}");
                Require(form.DisplayRectangle.Contains(client.Bounds), "Workspace stays inside the form's display rectangle");
            }

            void VerifyBackstage()
            {
                ribbon.FileMenu.PerformClick();
                Application.DoEvents();
                Require(ribbon.IsBackstageOpen, "Backstage opens over native MDI");
                Point study = new(client.Left + client.Width / 2, client.Top + client.Height / 2);
                Require(form.GetChildAtPoint(study, GetChildAtPointSkip.Invisible) is { } front && !ReferenceEquals(front, client),
                    "Backstage is above the MDI client in z-order");
                ribbon.FileMenu.CloseDropDown();
                Application.DoEvents();
                Require(!ribbon.IsBackstageOpen && ReferenceEquals(form.GetChildAtPoint(study, GetChildAtPointSkip.Invisible), client),
                    "Closing Backstage exposes the MDI client");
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

    [DllImport("user32.dll")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);
}
