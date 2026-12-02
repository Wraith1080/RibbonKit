using System.Runtime.CompilerServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

internal interface IRibbonContentChrome
{
    void SetAppearance(RibbonContentAppearance appearance);
}

internal sealed class RibbonContentChrome : RibbonContentChromeWindow, IRibbonContentChrome
{
    private static readonly ConditionalWeakTable<Control, IRibbonContentChrome> Installed = new();
    private readonly RibbonRenderer _renderer = new();
    private RibbonContentAppearance _appearance;
    private bool _hot, _pressed;

    internal static void Apply(Control control, RibbonContentAppearance appearance)
    {
        if (!Installed.TryGetValue(control, out var chrome))
        {
            chrome = control switch
            {
                ComboBox { DropDownStyle: ComboBoxStyle.DropDownList, DrawMode: DrawMode.Normal } combo => new RibbonContentComboChrome(combo),
                NumericUpDown number when RibbonContentNumericChrome.TryCreate(number, appearance) is { } spinner => spinner,
                Button or RadioButton or GroupBox or TabControl => new RibbonContentChrome(control, appearance),
                _ => null
            };
            if (chrome is null) return;
            Installed.Add(control, chrome);
        }
        chrome.SetAppearance(appearance);
    }

    private RibbonContentChrome(Control control, RibbonContentAppearance appearance) : base(control)
    {
        _appearance = appearance;
        MirrorDeviceContext = control is TabControl;
        control.Disposed += (_, _) => _renderer.Dispose();
        control.Enter += Invalidate;
        control.Leave += Invalidate;
        control.TextChanged += Invalidate;
        control.RightToLeftChanged += Invalidate;
        if (control is TabControl tabs) tabs.SelectedIndexChanged += Invalidate;
        if (control is RadioButton radio) radio.CheckedChanged += Invalidate;
        if (control is not ButtonBase) return;
        control.MouseEnter += (_, _) => { _hot = true; control.Invalidate(); };
        control.MouseLeave += (_, _) => { _hot = false; control.Invalidate(); };
        control.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) SetPressed(true); };
        control.MouseUp += (_, e) => { if (e.Button == MouseButtons.Left) SetPressed(false); };
        control.MouseCaptureChanged += (_, _) => { if (!control.Capture) SetPressed(false); };
        control.KeyDown += (_, e) => { if (e.KeyCode == Keys.Space) SetPressed(true); };
        control.KeyUp += (_, e) => { if (e.KeyCode == Keys.Space) SetPressed(false); };
        control.LostFocus += (_, _) => SetPressed(false);
    }

    public void SetAppearance(RibbonContentAppearance appearance)
    {
        _appearance = appearance;
        Control.Invalidate();
    }

    protected override bool HandlesPaint => base.HandlesPaint && Control switch
    {
        TabControl tabs => tabs.Alignment == TabAlignment.Top && tabs.Appearance == TabAppearance.Normal &&
            tabs.DrawMode == TabDrawMode.Normal && !tabs.Multiline && tabs.ImageList is null,
        RadioButton radio => radio.Appearance == Appearance.Normal && radio.Image is null && radio.FlatStyle != FlatStyle.System &&
            radio.CheckAlign == ContentAlignment.MiddleLeft && radio.TextAlign == ContentAlignment.MiddleLeft,
        Button button => button.Image is null && button.FlatStyle != FlatStyle.System && button.TextAlign == ContentAlignment.MiddleCenter,
        GroupBox group => group.FlatStyle != FlatStyle.System,
        _ => false
    };

    private void Invalidate(object? sender, EventArgs e) => Control.Invalidate();
    private void SetPressed(bool pressed)
    {
        if (_pressed == pressed) return;
        _pressed = pressed;
        Control.Invalidate();
    }

    protected override void Draw(Graphics graphics, Rectangle bounds)
    {
        var theme = _appearance.Theme;
        var context = new RibbonPaintContext(graphics, bounds, theme, Control.Font, Control.DeviceDpi) { RightToLeft = Control.RightToLeft == RightToLeft.Yes };
        switch (Control)
        {
            case TabControl tabs: DrawTabs(context, tabs); break;
            case GroupBox group: DrawGroup(context, group); break;
            case RadioButton radio: DrawRadio(context, radio); break;
            case Button button: DrawButton(context, button); break;
        }
    }

    private void DrawTabs(RibbonPaintContext context, TabControl tabs)
    {
        var graphics = context.Graphics;
        var theme = context.Theme;
        graphics.Clear(_appearance.BackgroundColor);
        if (tabs.TabCount == 0) return;

        bool mirrored = context.RightToLeft && tabs.RightToLeftLayout;
        var page = PhysicalBounds(Rectangle.Inflate(tabs.DisplayRectangle, 3, 3));
        var selected = tabs.SelectedIndex >= 0 ? HeaderBounds(tabs.SelectedIndex) : Rectangle.Empty;
        var connection = new Rectangle(selected.Left + 1, page.Top, Math.Max(0, selected.Width - 2), page.Height);
        var background = new RibbonFill(_appearance.BackgroundColor);
        RibbonContentTheming.DrawFrame(_renderer, context with { Bounds = page, HeaderBodyConnectionBounds = connection }, background, theme.Border);
        for (int index = 0; index < tabs.TabCount; index++)
        {
            var header = HeaderBounds(index);
            if (header.Width <= 0 || header.Height <= 0) continue;
            bool active = index == tabs.SelectedIndex;
            RibbonContentTheming.DrawFrame(_renderer, context with { Bounds = header, IsBottomEdgeConnected = active }, background, theme.Border);
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            if (context.RightToLeft) flags |= TextFormatFlags.RightToLeft;
            TextRenderer.DrawText(graphics, tabs.TabPages[index].Text, tabs.Font, header,
                active ? _appearance.Foreground : theme.SecondaryText, flags);
            if (active && tabs.Focused && KeyboardCuesVisible(tabs, focus: true))
                ControlPaint.DrawFocusRectangle(graphics, Rectangle.Inflate(header, -3, -3));
        }

        Rectangle HeaderBounds(int index)
        {
            var tab = PhysicalBounds(Rectangle.Inflate(tabs.GetTabRect(index), -1, -1));
            int bottom = index == tabs.SelectedIndex ? page.Top : Math.Min(tab.Bottom, page.Top - 2);
            return Rectangle.FromLTRB(tab.Left, tab.Top, tab.Right, bottom);
        }

        Rectangle PhysicalBounds(Rectangle bounds) => mirrored ? RibbonDirection.Mirror(bounds, context.Bounds) : bounds;
    }

    private void DrawGroup(RibbonPaintContext context, GroupBox group)
    {
        context.Graphics.Clear(group.BackColor.A == 255 ? group.BackColor : _appearance.BackgroundColor);
        var frame = Rectangle.FromLTRB(0, group.Font.Height / 2, group.Width, group.Height);
        RibbonContentTheming.DrawFrame(_renderer, context with { Bounds = frame }, new(Color.Transparent), context.Theme.Border);
        if (group.Text.Length == 0) return;
        var flags = TextFlags(group, context.RightToLeft);
        int inset = RibbonLayoutEngine.Scale(8, group.DeviceDpi);
        int width = Math.Clamp(TextRenderer.MeasureText(group.Text, group.Font, Size.Empty, flags).Width, 0, Math.Max(0, group.Width - 2 * inset));
        var title = context.Directional(new(inset, 0, width, group.Font.Height));
        using var background = new SolidBrush(group.BackColor.A == 255 ? group.BackColor : _appearance.BackgroundColor);
        context.Graphics.FillRectangle(background, title);
        TextRenderer.DrawText(context.Graphics, group.Text, group.Font, title, group.Enabled ? group.ForeColor : context.Theme.DisabledForeground, flags);
    }

    private void DrawRadio(RibbonPaintContext context, RadioButton radio)
    {
        context.Graphics.Clear(radio.BackColor.A == 255 ? radio.BackColor : _appearance.BackgroundColor);
        var flags = TextFlags(radio, context.RightToLeft) | TextFormatFlags.NoPadding;
        int labelWidth = TextRenderer.MeasureText(radio.Text, radio.Font, Size.Empty, flags).Width;
        int preferredSize = Math.Min(context.Bounds.Height, RibbonLayoutEngine.Scale(16, radio.DeviceDpi));
        int inset = RibbonLayoutEngine.Scale(2, radio.DeviceDpi);
        int textStart = Math.Min(inset + preferredSize + RibbonLayoutEngine.Scale(7, radio.DeviceDpi), Math.Max(0, radio.Width - labelWidth));
        int size = Math.Min(preferredSize, Math.Max(0, textStart - inset - RibbonLayoutEngine.Scale(3, radio.DeviceDpi)));
        var glyph = context.Directional(new(inset, (radio.Height - size) / 2, size, size));
        var text = context.Directional(new(textStart, 0, Math.Max(0, radio.Width - textStart), radio.Height));
        if (size > 0)
            RibbonContentTheming.DrawRadioIndicator(_renderer, context with { Bounds = glyph, Hot = _hot, Focused = radio.Focused }, radio.Checked, radio.Enabled);
        if (context.RightToLeft) flags |= TextFormatFlags.Right;
        TextRenderer.DrawText(context.Graphics, radio.Text, radio.Font, text, radio.Enabled ? radio.ForeColor : context.Theme.DisabledForeground, flags);
        if (radio.Focused && KeyboardCuesVisible(radio, focus: true)) ControlPaint.DrawFocusRectangle(context.Graphics, text);
    }

    private void DrawButton(RibbonPaintContext context, Button button)
    {
        context.Graphics.Clear(_appearance.BackgroundColor);
        var theme = context.Theme;
        var options = theme.OptionsAppearance;
        var fill = !button.Enabled ? options?.ButtonDisabledBackground : _pressed ? options?.ButtonPressedBackground ?? theme.Pressed
            : _hot ? options?.ButtonHoverBackground ?? theme.Hover : options?.ButtonBackground;
        var border = options is { ButtonBorderColor.IsEmpty: false } ? options.ButtonBorderColor : theme.EditorBorderColor;
        RibbonContentTheming.DrawFrame(_renderer, context, fill ?? new(theme.EditorColor), border, theme.OptionsButtonCornerRadius);
        TextRenderer.DrawText(context.Graphics, button.Text, button.Font, context.Bounds,
            button.Enabled ? _appearance.Foreground : theme.DisabledForeground, TextFlags(button, context.RightToLeft) | TextFormatFlags.HorizontalCenter);
        if (button.Focused && KeyboardCuesVisible(button, focus: true))
            ControlPaint.DrawFocusRectangle(context.Graphics, Rectangle.Inflate(context.Bounds, -3, -3));
    }

    private static TextFormatFlags TextFlags(Control control, bool rtl)
    {
        var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.PreserveGraphicsClipping;
        if (rtl) flags |= TextFormatFlags.RightToLeft;
        if (!KeyboardCuesVisible(control, focus: false)) flags |= TextFormatFlags.HidePrefix;
        return flags;
    }

    private static bool KeyboardCuesVisible(Control control, bool focus)
    {
        const int queryUiState = 0x0129, hideFocus = 1, hideAccelerators = 2;
        return ((int)SendMessage(control.Handle, queryUiState, 0, 0) & (focus ? hideFocus : hideAccelerators)) == 0;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);
}
