using System.Globalization;
using System.Runtime.InteropServices;

namespace RibbonKit.WinForms.Samples;

internal sealed class ControlSamplesWindow : Form
{
    private const int FieldHeight = 34;

    private readonly RibbonControl _ribbon;
    private readonly ListBox _list = new();
    private readonly CheckedListBox _checklist = new() { CheckOnClick = true };
    private readonly TreeView _tree = new();
    private readonly ListView _details = new() { View = View.Details, ShowGroups = false, FullRowSelect = true };
    private readonly TextBox _notes = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, WordWrap = true };
    private readonly TabControl _tabs;
    private readonly CheckBox _rtl = new() { Text = "Right-to-left", AutoSize = true };
    private readonly CheckBox _short = new() { Text = "Fewer items", AutoSize = true };
    private readonly RibbonRenderer _chrome = new();
    private RibbonTheme _theme = RibbonThemes.Office2024Light;

    internal static void Open(Form owner, RibbonControl ribbon)
    {
        var window = owner.OwnedForms.OfType<ControlSamplesWindow>().FirstOrDefault();
        if (window is null)
        {
            window = new(ribbon);
            window.Show(owner);
        }
        else
        {
            window.Activate();
        }
    }

    private ControlSamplesWindow(RibbonControl ribbon)
    {
        _ribbon = ribbon;
        SuspendLayout();
        Text = "RibbonKit Control Samples";
        Name = "RibbonControlSamplesWindow";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new(760, 520);
        MinimumSize = new(640, 400);
        ShowInTaskbar = false;
        _tabs = new SampleTabs(this) { Dock = DockStyle.Fill };

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new(12), ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.RowStyles.Add(new(SizeType.Percent, 100));
        var tools = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
        var ribbonRtl = new CheckBox { Name = "RibbonDirection", Text = "RTL ribbon", AutoSize = true, Checked = ribbon.RightToLeft == RightToLeft.Yes };
        var language = new ComboBox { Name = "RibbonLanguage", AccessibleName = "Ribbon language", DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
        language.Items.AddRange(["English", "العربية"]);
        language.SelectedIndex = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? 1 : 0;
        ribbonRtl.CheckedChanged += (_, _) => ribbon.RightToLeft = ribbonRtl.Checked ? RightToLeft.Yes : RightToLeft.No;
        language.SelectedIndexChanged += (_, _) =>
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language.SelectedIndex == 1 ? "ar" : "en");
            RibbonLocalization.Refresh();
        };
        tools.Controls.AddRange([_rtl, _short, ribbonRtl, language]);
        layout.Controls.Add(tools, 0, 0);
        layout.Controls.Add(_tabs, 0, 1);
        Controls.Add(layout);

        var lists = new TabPage("Lists and trees");
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new(6), ColumnCount = 2, RowCount = 2 };
        for (int index = 0; index < 2; index++)
        {
            grid.ColumnStyles.Add(new(SizeType.Percent, 50));
            grid.RowStyles.Add(new(SizeType.Percent, 50));
        }
        _details.Columns.Add("Document", 135);
        _details.Columns.Add("Revision", 70);
        grid.Controls.Add(ScrollGroup("ListBox", _list), 0, 0);
        grid.Controls.Add(ScrollGroup("CheckedListBox", _checklist), 1, 0);
        grid.Controls.Add(ScrollGroup("TreeView", _tree), 0, 1);
        grid.Controls.Add(ScrollGroup("ListView", _details), 1, 1);
        lists.Controls.Add(grid);

        var fields = new TabPage("Fields and buttons");
        var content = new UserControl { Dock = DockStyle.Fill, Padding = new(6) };
        var fieldLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        fieldLayout.RowStyles.Add(new(SizeType.AutoSize));
        fieldLayout.RowStyles.Add(new(SizeType.Percent, 100));
        var inputs = new SampleGroupBox(this) { Text = "Editors and commands", AutoSize = true, Dock = DockStyle.Fill, Padding = new(8) };
        var field = new TextBox { Name = "InheritedDirectionEditor", Width = 140, Text = "Report A4", BorderStyle = BorderStyle.None };
        var choice = new SampleThemedComboBox { Name = "ControlSampleStatus", Width = 100, DropDownStyle = ComboBoxStyle.DropDownList, DrawFieldBorder = false };
        choice.Items.AddRange(["Draft", "Final"]);
        choice.SelectedIndex = 0;
        var copies = new SampleNumericUpDown(this) { Width = 64, Minimum = 1, Maximum = 20, Value = 2, BorderStyle = BorderStyle.None };
        var apply = new SampleButton(this) { Text = "Apply", FlatStyle = FlatStyle.Flat, AutoSize = true, MinimumSize = new(0, FieldHeight) };
        var check = new CheckBox { Text = "Include notes", AutoSize = true, FlatStyle = FlatStyle.Flat, Checked = true };
        var compact = new SampleRadio(this) { Text = "Compact", AutoSize = true, FlatStyle = FlatStyle.Flat, Checked = true };
        var detailed = new SampleRadio(this) { Text = "Detailed", AutoSize = true, FlatStyle = FlatStyle.Flat };
        _notes.Lines = Enumerable.Range(1, 54).Select(index => $"Note {index}   Sample document text").ToArray();
        apply.Click += (_, _) => _notes.AppendText($"{Environment.NewLine}{field.Text}   {choice.Text}   {copies.Value} copies   {(compact.Checked ? "Compact" : "Detailed")}{(check.Checked ? "   Include notes" : "")}");
        var editorRows = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 1, RowCount = 2 };
        var controls = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        var choices = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        controls.Controls.AddRange([FieldLabel("Name"), Frame(field), FieldLabel("Status"), Frame(choice), FieldLabel("Copies"), Frame(copies), apply]);
        var explicitLeft = new TextBox { Name = "LeftToRightEditor", AccessibleName = "Left-to-right text field",
            Width = 132, Text = "ID-27 — تقرير", BorderStyle = BorderStyle.None, RightToLeft = RightToLeft.No };
        choices.Controls.AddRange([check, compact, detailed, FieldLabel("LTR field"), Frame(explicitLeft)]);
        editorRows.Controls.Add(controls, 0, 0);
        editorRows.Controls.Add(choices, 0, 1);
        inputs.Controls.Add(editorRows);
        fieldLayout.Controls.Add(inputs, 0, 0);
        fieldLayout.Controls.Add(ScrollGroup("Multiline TextBox", _notes), 0, 1);
        content.Controls.Add(fieldLayout);
        fields.Controls.Add(content);
        _tabs.TabPages.AddRange([lists, fields]);

        _rtl.CheckedChanged += (_, _) =>
        {
            _tabs.RightToLeft = _rtl.Checked ? RightToLeft.Yes : RightToLeft.No;
            _tabs.RightToLeftLayout = _rtl.Checked;
        };
        _short.CheckedChanged += (_, _) => PopulateLists();
        PopulateLists();
        ApplyTheme(_ribbon.Theme);
        _ribbon.ThemeChanged += OnRibbonThemeChanged;
        ResumeLayout();

        static Label FieldLabel(string text) => new() { Text = text, AutoSize = true, MinimumSize = new(0, FieldHeight), TextAlign = ContentAlignment.MiddleLeft };
    }

    private void OnRibbonThemeChanged(object? sender, EventArgs e) => ApplyTheme(_ribbon.Theme);

    private void ApplyTheme(RibbonTheme theme)
    {
        _theme = theme;
        RibbonContentTheming.Apply(this, new(theme, RibbonContentSurface.OptionsDialog, new(theme.Surface)));
        Invalidate(invalidateChildren: true);
    }

    private static RibbonContentFrame Frame(Control field)
    {
        var frame = new RibbonContentFrame { Size = new(field.Width + 16, FieldHeight), Padding = new(8, 3, 8, 3) };
        frame.Controls.Add(field);
        frame.Layout += (_, _) =>
        {
            var area = frame.DisplayRectangle;
            int height = Math.Min(area.Height, field is NumericUpDown number ? number.PreferredHeight : field.PreferredSize.Height);
            var bounds = new Rectangle(area.X, area.Y + (area.Height - height) / 2, Math.Max(0, area.Width), height);
            if (field.Bounds != bounds) field.Bounds = bounds;
        };
        frame.PerformLayout();
        return frame;
    }

    private GroupBox ScrollGroup(string title, Control control)
    {
        var group = new SampleGroupBox(this) { Text = title, Dock = DockStyle.Fill, Padding = new(8) };
        var well = new Panel { Dock = DockStyle.Fill };
        control.AccessibleName = title;
        var frame = new RibbonContentFrame { Dock = DockStyle.Fill };
        frame.Controls.Add(new RibbonThemedScrollHost(control) { Dock = DockStyle.Fill });
        well.Controls.Add(frame);
        group.Controls.Add(well);
        return group;
    }

    private void DrawTab(Graphics graphics, Rectangle bounds, int index)
    {
        var tab = _tabs.TabPages[index];
        var selected = index == _tabs.SelectedIndex;
        var context = new RibbonPaintContext(graphics, bounds, _theme, _tabs.Font, _tabs.DeviceDpi) { IsBottomEdgeConnected = selected };
        RibbonContentTheming.DrawFrame(_chrome, context, new(_theme.Surface), _theme.Border);
        TextRenderer.DrawText(graphics, tab.Text, _tabs.Font, bounds, selected ? _theme.Foreground : _theme.SecondaryText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private sealed class SampleTabs : TabControl
    {
        private const uint GdiError = uint.MaxValue;
        private readonly ControlSamplesWindow _owner;

        [DllImport("gdi32.dll")]
        private static extern uint SetLayout(nint deviceContext, uint layout);

        internal SampleTabs(ControlSamplesWindow owner)
        {
            _owner = owner;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnRightToLeftLayoutChanged(EventArgs e)
        {
            // The buffered blit leaves an unpainted edge when Windows mirrors the tab HWND.
            SetStyle(ControlStyles.OptimizedDoubleBuffer, !RightToLeftLayout);
            base.OnRightToLeftLayoutChanged(e);
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (RightToLeftLayout) return;
            using var background = new SolidBrush(_owner.BackColor);
            e.Graphics.FillRectangle(background, e.ClipRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!RightToLeftLayout)
            {
                PaintTabs(e.Graphics, mirrored: false);
                return;
            }

            // Use physical pixels for both GDI text and GDI+ shapes. The native tab
            // still mirrors hit testing and child layout in its own coordinates.
            var dc = e.Graphics.GetHdc();
            try
            {
                uint previous = SetLayout(dc, 0);
                try
                {
                    using var graphics = Graphics.FromHdc(dc);
                    using var background = new SolidBrush(_owner.BackColor);
                    graphics.FillRectangle(background, ClientRectangle);
                    PaintTabs(graphics, mirrored: true);
                }
                finally
                {
                    if (previous != GdiError) SetLayout(dc, previous);
                }
            }
            finally { e.Graphics.ReleaseHdc(dc); }
        }

        private void PaintTabs(Graphics graphics, bool mirrored)
        {
            if (TabCount == 0) return;
            var theme = _owner._theme;
            var page = PhysicalBounds(Rectangle.Inflate(DisplayRectangle, 3, 3));
            var selected = SelectedIndex >= 0 ? HeaderBounds(SelectedIndex) : Rectangle.Empty;
            var connection = new Rectangle(selected.Left + 1, page.Top, Math.Max(0, selected.Width - 2), page.Height);
            var context = new RibbonPaintContext(graphics, page, theme, Font, DeviceDpi) { HeaderBodyConnectionBounds = connection };
            RibbonContentTheming.DrawFrame(_owner._chrome, context, new(theme.Surface), theme.Border);
            for (int index = 0; index < TabCount; index++)
            {
                var header = HeaderBounds(index);
                _owner.DrawTab(graphics, header, index);
                if (index == SelectedIndex && Focused && ShowFocusCues)
                    ControlPaint.DrawFocusRectangle(graphics, Rectangle.Inflate(header, -3, -3));
            }

            Rectangle HeaderBounds(int index)
            {
                var tab = PhysicalBounds(Rectangle.Inflate(GetTabRect(index), -1, -1));
                int bottom = index == SelectedIndex ? page.Top : Math.Min(tab.Bottom, page.Top - 2);
                return Rectangle.FromLTRB(tab.Left, tab.Top, tab.Right, bottom);
            }

            Rectangle PhysicalBounds(Rectangle bounds) => mirrored
                ? new(ClientSize.Width - bounds.Right, bounds.Top, bounds.Width, bounds.Height) : bounds;
        }

        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
    }

    private sealed class SampleNumericUpDown : NumericUpDown
    {
        private readonly ControlSamplesWindow _owner;
        private readonly TextBox? _edit;
        private readonly Control? _buttons;
        private bool _arranging;
        private bool? _pressedUp;

        internal SampleNumericUpDown(ControlSamplesWindow owner)
        {
            _owner = owner;
            // The centered borderless editor leaves strips of the parent visible above and below it.
            SetStyle(ControlStyles.Opaque, false);
            // Keep the native edit and spinner, including validation, mouse repeat and keyboard input.
            if (Controls.Count != 2 || Controls.OfType<TextBox>().FirstOrDefault() is not { } edit) return;
            _edit = edit;
            _buttons = ReferenceEquals(Controls[0], edit) ? Controls[1] : Controls[0];
            _buttons.Paint += PaintButtons;
            _buttons.MouseCaptureChanged += (_, _) => { if (!_buttons.Capture) _pressedUp = null; };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            PerformLayout();
        }

        protected override void OnRightToLeftChanged(EventArgs e)
        {
            base.OnRightToLeftChanged(e);
            PerformLayout();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            PerformLayout();
        }

        protected override void OnTextBoxResize(object? source, EventArgs e)
        {
            // The stock editor resize handler restores the original button width.
            if (_arranging) return;
            base.OnTextBoxResize(source, e);
            PerformLayout();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            if (_arranging) return;
            _arranging = true;
            try
            {
                base.OnLayout(e);
                if (_edit is null || _buttons is null || SystemInformation.HighContrast) return;
                int buttonWidth = Math.Min(ClientSize.Width / 2, (int)Math.Round(23 * DeviceDpi / 96d));
                int editorWidth = ClientSize.Width - buttonWidth;
                int editorHeight = Math.Min(ClientSize.Height, _edit.PreferredHeight);
                bool buttonsOnLeft = (UpDownAlign == LeftRightAlignment.Left) != (RightToLeft == RightToLeft.Yes);
                _edit.Bounds = new(buttonsOnLeft ? buttonWidth : 0, (ClientSize.Height - editorHeight) / 2, editorWidth, editorHeight);
                _buttons.Bounds = new(buttonsOnLeft ? 0 : editorWidth, 0, buttonWidth, ClientSize.Height);
            }
            finally { _arranging = false; }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && _buttons is { Capture: true } buttons)
                _pressedUp = e.Y < buttons.Top + buttons.Height / 2;
        }

        private void PaintButtons(object? sender, PaintEventArgs e)
        {
            if (sender is not Control buttons || SystemInformation.HighContrast) return;
            var bounds = buttons.ClientRectangle;
            int half = bounds.Height / 2;
            var upper = new Rectangle(0, 0, bounds.Width, half);
            var lower = new Rectangle(0, half, bounds.Width, bounds.Height - half);
            var pointer = buttons.PointToClient(MousePosition);
            Draw(upper, up: true);
            Draw(lower, up: false);

            void Draw(Rectangle slot, bool up)
            {
                bool hot = slot.Contains(pointer);
                var context = new RibbonPaintContext(e.Graphics, slot, _owner._theme, Font, DeviceDpi)
                {
                    Hot = hot && !buttons.Capture,
                    Pressed = hot && buttons.Capture && _pressedUp == up
                };
                RibbonContentTheming.DrawSpinButton(_owner._chrome, context, up, Enabled);
            }
        }
    }

    private sealed class SampleRadio : RadioButton
    {
        private readonly ControlSamplesWindow _owner;
        private bool _hot;

        internal SampleRadio(ControlSamplesWindow owner)
        {
            _owner = owner;
            // ButtonBase's opaque style expects its painter to erase the reused buffer.
            SetStyle(ControlStyles.Opaque, false);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            if (SystemInformation.HighContrast) return base.GetPreferredSize(proposedSize);
            var text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            return new(Scale(16 + 7 + 4) + text.Width, Math.Max(Scale(20), text.Height));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (SystemInformation.HighContrast) { base.OnPaint(e); return; }
            int size = Scale(16);
            int inset = Scale(2);
            int textStart = inset + size + Scale(7);
            bool rtl = RightToLeft == RightToLeft.Yes;
            var bounds = ClientRectangle;
            var glyph = new Rectangle(rtl ? bounds.Right - inset - size : inset, (bounds.Height - size) / 2, size, size);
            var text = new Rectangle(rtl ? inset : textStart, 0, Math.Max(0, bounds.Width - textStart - inset), bounds.Height);
            var theme = _owner._theme;
            var context = new RibbonPaintContext(e.Graphics, glyph, theme, Font, DeviceDpi) { Hot = _hot, Focused = Focused };
            RibbonContentTheming.DrawRadioIndicator(_owner._chrome, context, Checked, Enabled);
            var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping;
            if (rtl) flags |= TextFormatFlags.RightToLeft | TextFormatFlags.Right;
            if (!ShowKeyboardCues) flags |= TextFormatFlags.HidePrefix;
            TextRenderer.DrawText(e.Graphics, Text, Font, text, Enabled ? ForeColor : theme.DisabledForeground, flags);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, text);
        }

        protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hot = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = false; Invalidate(); }

        private int Scale(int value) => (int)Math.Round(value * DeviceDpi / 96d);
    }

    private sealed class SampleGroupBox(ControlSamplesWindow owner) : GroupBox
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            var bounds = Rectangle.FromLTRB(0, Font.Height / 2, Width, Height);
            var theme = owner._theme;
            RibbonContentTheming.DrawFrame(owner._chrome, new(e.Graphics, bounds, theme, Font, DeviceDpi), new(Color.Transparent), theme.Border);
            if (Text.Length == 0) return;
            var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
            if (RightToLeft == RightToLeft.Yes) flags |= TextFormatFlags.RightToLeft;
            if (!ShowKeyboardCues) flags |= TextFormatFlags.HidePrefix;
            int inset = (int)Math.Round(8 * DeviceDpi / 96d);
            int labelWidth = Math.Clamp(TextRenderer.MeasureText(Text, Font, Size.Empty, flags).Width, 0, Math.Max(0, Width - 2 * inset));
            var label = new Rectangle(RightToLeft == RightToLeft.Yes ? Width - inset - labelWidth : inset, 0, labelWidth, Font.Height);
            using var background = new SolidBrush(BackColor);
            e.Graphics.FillRectangle(background, label);
            TextRenderer.DrawText(e.Graphics, Text, Font, label, Enabled ? ForeColor : theme.DisabledForeground, flags);
        }
    }

    private sealed class SampleButton(ControlSamplesWindow owner) : Button
    {
        private bool _hot, _pressed;

        protected override void OnPaint(PaintEventArgs e)
        {
            var theme = owner._theme;
            if (SystemInformation.HighContrast) { base.OnPaint(e); return; }
            using var background = new SolidBrush(Parent?.BackColor ?? theme.Surface);
            e.Graphics.FillRectangle(background, ClientRectangle);
            var options = theme.OptionsAppearance;
            var fill = !Enabled ? options?.ButtonDisabledBackground : _pressed ? options?.ButtonPressedBackground ?? theme.Pressed
                : _hot ? options?.ButtonHoverBackground ?? theme.Hover : options?.ButtonBackground;
            RibbonContentTheming.DrawFrame(owner._chrome, new(e.Graphics, ClientRectangle, theme, Font, DeviceDpi),
                fill ?? new(BackColor), FlatAppearance.BorderColor.IsEmpty ? theme.Border : FlatAppearance.BorderColor, theme.OptionsButtonCornerRadius);
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            if (RightToLeft == RightToLeft.Yes) flags |= TextFormatFlags.RightToLeft;
            if (!ShowKeyboardCues) flags |= TextFormatFlags.HidePrefix;
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : theme.DisabledForeground, flags);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -3, -3));
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hot = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) _pressed = true; Invalidate(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); _pressed = false; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space) { _pressed = true; Invalidate(); } }
        protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); _pressed = false; Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); _pressed = false; Invalidate(); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ribbon.ThemeChanged -= OnRibbonThemeChanged;
            _chrome.Dispose();
        }
        base.Dispose(disposing);
    }

    private void PopulateLists()
    {
        int count = _short.Checked ? 3 : 80;
        _list.Items.Clear();
        _checklist.Items.Clear();
        _tree.Nodes.Clear();
        _details.Items.Clear();
        for (int index = 1; index <= count; index++)
        {
            string document = $"Document {index:00}";
            _list.Items.Add(document);
            _checklist.Items.Add(document, index % 7 == 0);
            var node = _tree.Nodes.Add(document);
            if (index % 4 == 0) node.Nodes.Add("Document details");
            _details.Items.Add(new ListViewItem([document, $"v{index % 5 + 1}"]));
        }
    }
}
