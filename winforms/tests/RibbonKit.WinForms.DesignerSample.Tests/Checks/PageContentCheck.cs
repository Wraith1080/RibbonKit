using RibbonKit.WinForms;

namespace RibbonKitDesignerConsumer;

public partial class DesignerForm
{
    internal void VerifyPageContent()
    {
        Require(infoPage.ContentType == typeof(BackstageInfoControl) && printPage.ContentType == typeof(BackstagePrintControl), "Designer-authored ContentType assignments");
        Require(infoPage.Content is BackstageInfoControl && printPage.Content is BackstagePrintControl, "All declared page instances exist after InitializeComponent, before Form.Load or File clicks");
        var infoAtInitialization = (BackstageInfoControl)infoPage.Content!; var printAtInitialization = (BackstagePrintControl)printPage.Content!;
        Require(infoAtInitialization.Parent is null && printAtInitialization.Parent is null && !ribbon.IsBackstageOpen, "Initialization does not open Backstage or parent its page bodies");
        bool shown = Visible, originalDark = ribbon.DarkMode; var animation = ribbon.AnimationLevel;
        bool readyAtLoad = false;
        EventHandler loaded = (_, _) =>
        {
            readyAtLoad = ReferenceEquals(infoAtInitialization, infoPage.Content) && ReferenceEquals(printAtInitialization, printPage.Content);
            if (printPage.Content is BackstagePrintControl printBody) ChildControls(printBody).OfType<ComboBox>().Single().SelectedIndex = 1;
        };
        Load += loaded;
        ribbon.AnimationLevel = RibbonAnimationLevel.None;
        if (!shown) { ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Location = new Point(-16000, -16000); Show(); }
        try
        {
            Require(readyAtLoad || shown, "Form.Load can access both existing page instances");
            ribbon.IsBackstageOpen = true; Application.DoEvents();
            Require(ribbon.IsBackstageOpen && ReferenceEquals(infoAtInitialization, infoPage.Content) && ReferenceEquals(printAtInitialization, printPage.Content), "Opening reuses both initialized page instances");
            var info = (BackstageInfoControl)infoPage.Content!;
            Require(ChildControls(info).OfType<TableLayoutPanel>().Any() && ChildControls(info).OfType<FlowLayoutPanel>().Any(), "Ordinary designer-authored table and flow layouts");
            info.NotesEditor.Text = "Notes retained across pages"; info.NotesEditor.Select(2, 5); var handle = info.NotesEditor.Handle;
            ribbon.Backstage.SelectedPage = printPage; Application.DoEvents();
            var print = printPage.Content as BackstagePrintControl; Require(print is not null, "Switching reuses the initialized Print page");
            var orientation = ChildControls(print!).OfType<ComboBox>().Single(); Require(orientation.SelectedIndex == 1, "Print settings assigned in Form.Load survive first activation"); var printHandle = orientation.Handle;
            Require(orientation.DrawMode == DrawMode.OwnerDrawFixed && orientation.Parent is RibbonContentFrame &&
                ChildControls(info).OfType<TextBox>().All(editor => editor.Parent is RibbonContentFrame && editor.BorderStyle == BorderStyle.None),
                "Both pages use themed frames and Print uses the themed native combo.");
            ribbon.DarkMode = true;
            VerifyEditorColors(info, orientation);
            ribbon.Backstage.SelectedPage = infoPage; ribbon.IsBackstageOpen = false; ribbon.IsBackstageOpen = true; Application.DoEvents();
            Require(ReferenceEquals(info, infoPage.Content) && info.NotesEditor.Handle == handle && info.NotesEditor.Text == "Notes retained across pages"
                && info.NotesEditor.SelectionStart == 2 && info.NotesEditor.SelectionLength == 5, "Info identity, HWND, notes and selection retained across switching and reopening");
            ribbon.Backstage.SelectedPage = printPage;
            Require(ReferenceEquals(print, printPage.Content) && orientation.Handle == printHandle && orientation.SelectedIndex == 1, "Print editor identity and selected value retained");
            ribbon.DarkMode = false;
            VerifyEditorColors(info, orientation);
            ribbon.Backstage.SelectedPage = infoPage; ribbon.IsBackstageOpen = false;
        }
        finally { Load -= loaded; ribbon.DarkMode = originalDark; ribbon.AnimationLevel = animation; if (!shown) Hide(); }
    }

    internal static void VerifyPageContentLayout()
    {
        foreach (int dpi in new[] { 96, 120, 144, 192 })
        foreach (bool rtl in new[] { false, true })
        {
            VerifyLayout(new BackstageInfoControl(), "actionsPanel", dpi, rtl);
            VerifyLayout(new BackstagePrintControl(), "colorCheckBox", dpi, rtl);
        }

        static void VerifyLayout(UserControl page, string lastRow, int dpi, bool rtl)
        {
            using var form = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-16000, -16000) };
            page.Dock = DockStyle.Fill;
            form.Controls.Add(page);
            form.Show();
            Application.DoEvents();
            var viewport = (Panel)page.Controls["pageViewport"]!;
            var layout = (TableLayoutPanel)viewport.Controls["pageLayout"]!;
            // Keep the actual monitor DPI and simulate the spacing and font at
            // the other scales, with a narrow, short content viewport.
            float ratio = (float)dpi / page.DeviceDpi;
            using var font = new Font(page.Font.FontFamily, page.Font.Size * ratio, page.Font.Style);
            page.Scale(new SizeF(ratio, ratio));
            page.Font = font;
            layout.RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
            form.ClientSize = new Size(Scale(245), Scale(135));
            Application.DoEvents();

            string scope = $"{page.Name}, {dpi} DPI layout, RTL={rtl}";
            var cells = layout.Controls.Cast<Control>().ToArray();
            Require(!cells.Any(cell => cell.Width <= 0 || cell.Height <= 0 || cell.Right > layout.ClientSize.Width),
                scope + " keeps all cells inside the table width.");
            for (int i = 0; i < cells.Length; ++i)
                for (int j = i + 1; j < cells.Length; ++j)
                    Require(!cells[i].Bounds.IntersectsWith(cells[j].Bounds), scope + $" overlaps {cells[i].Name} with {cells[j].Name}.");

            var help = layout.Controls["helpLabel"]!;
            Require(help.Height >= 2 * help.Font.Height, scope + " wraps the help text.");
            var last = layout.Controls[lastRow]!;
            if (last is FlowLayoutPanel actions)
            {
                var buttons = actions.Controls.OfType<Button>().ToArray();
                Require(buttons.All(button => actions.ClientRectangle.Contains(button.Bounds)) && !buttons[0].Bounds.IntersectsWith(buttons[1].Bounds),
                    scope + " gives the action buttons room to wrap.");
            }
            Require(viewport.VerticalScroll.Visible, scope + " scrolls the page at short heights.");
            viewport.ScrollControlIntoView(last);
            Require(viewport.RectangleToClient(last.RectangleToScreen(last.ClientRectangle)).Bottom <= viewport.ClientRectangle.Bottom,
                scope + " can scroll the last row into view.");

            int Scale(int logical) => (int)Math.Round(logical * dpi / 96d);
        }
    }

    private void VerifyEditorColors(BackstageInfoControl info, ComboBox orientation)
    {
        var theme = ribbon.Theme;
        var background = theme.EditorBackground.IsEmpty ? theme.Surface : theme.EditorBackground;
        var foreground = theme.EditorForeground.IsEmpty ? theme.Foreground : theme.EditorForeground;
        var fields = ChildControls(info).OfType<TextBox>().Cast<Control>().Append(orientation);
        Require(fields.All(field => field.BackColor.ToArgb() == background.ToArgb() && field.ForeColor.ToArgb() == foreground.ToArgb()),
            "Both visible and hidden Backstage pages apply the current palette to their nested native editors.");
    }
    internal void VerifyPageContentDisposal()
    {
        var info = infoPage.Content!; var print = printPage.Content!;
        Dispose(); Require(info.IsDisposed && print.IsDisposed, "Form/ribbon disposal releases both page-owned UserControls");
    }
}
