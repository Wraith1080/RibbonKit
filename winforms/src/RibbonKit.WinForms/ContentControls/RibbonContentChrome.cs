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
    private Point? _tabPointer;

    internal static void Apply(Control control, RibbonContentAppearance appearance)
    {
        if (!Installed.TryGetValue(control, out var chrome))
        {
            chrome = control switch
            {
                ComboBox { DropDownStyle: ComboBoxStyle.DropDownList or ComboBoxStyle.DropDown, DrawMode: DrawMode.Normal } combo => new RibbonContentComboChrome(combo),
                TextBox or ListBox or TreeView or ListView => new RibbonContentNativeBorder(control),
                Label label => new RibbonContentLabelChrome(label),
                NumericUpDown number when RibbonContentNumericChrome.TryCreate(number, appearance) is { } spinner => spinner,
                Button or CheckBox or RadioButton or GroupBox or TabControl => new RibbonContentChrome(control, appearance),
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
        if (control is TabControl tabs)
        {
            tabs.SelectedIndexChanged += Invalidate;
            tabs.MouseMove += (_, e) => UpdateTabPointer(tabs, e.Location);
            tabs.MouseLeave += (_, _) => UpdateTabPointer(tabs, null);
            tabs.VisibleChanged += (_, _) => { if (!tabs.Visible) _tabPointer = null; };
            tabs.EnabledChanged += (_, _) => { if (!tabs.Enabled) _tabPointer = null; };
            tabs.HandleDestroyed += (_, _) => _tabPointer = null;
        }
        if (control is RadioButton radio) radio.CheckedChanged += Invalidate;
        if (control is CheckBox check) check.CheckStateChanged += Invalidate;
        if (control is not ButtonBase) return;
        control.MouseMove += (_, e) => SetHot(control.ClientRectangle.Contains(e.Location));
        control.MouseLeave += (_, _) => SetHot(false);
        control.VisibleChanged += (_, _) => { if (!control.Visible) ResetButtonState(); };
        control.EnabledChanged += (_, _) => { if (!control.Enabled) ResetButtonState(); };
        control.HandleDestroyed += (_, _) => _hot = _pressed = false;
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
        CheckBox check => check.Appearance == Appearance.Normal && check.Image is null && check.FlatStyle != FlatStyle.System &&
            check.CheckAlign == ContentAlignment.MiddleLeft && check.TextAlign == ContentAlignment.MiddleLeft,
        Button button => button.Image is null && button.FlatStyle != FlatStyle.System && button.TextAlign == ContentAlignment.MiddleCenter,
        GroupBox group => group.FlatStyle != FlatStyle.System,
        _ => false
    };

    private void Invalidate(object? sender, EventArgs e) => Control.Invalidate();

    private void SetHot(bool hot)
    {
        hot = hot && Control.Enabled && Control.Visible;
        if (_hot == hot) return;
        _hot = hot;
        if (HandlesPaint) Control.Invalidate();
    }

    private void ResetButtonState() { SetHot(false); SetPressed(false); }

    private void SetPressed(bool pressed)
    {
        if (_pressed == pressed) return;
        _pressed = pressed;
        Control.Invalidate();
    }

    private static int HotTabIndex(TabControl tabs, Point? pointer)
    {
        if (pointer is not { } location || !tabs.ClientRectangle.Contains(location)) return -1;
        for (int index = 0; index < tabs.TabCount; index++)
            if (tabs.GetTabRect(index).Contains(location)) return index;
        return -1;
    }

    private void UpdateTabPointer(TabControl tabs, Point? pointer)
    {
        var previous = _tabPointer;
        _tabPointer = pointer;
        if (!tabs.Enabled || !HandlesPaint || HotTabIndex(tabs, previous) == HotTabIndex(tabs, pointer)) return;
        // Both GetTabRect and the mouse coordinates are in the native layout's direction.
        // The buffer is blitted in physical coordinates, so invalidate the entire header strip.
        tabs.Invalidate(new Rectangle(0, 0, tabs.ClientSize.Width, Math.Max(0, tabs.DisplayRectangle.Top)));
    }

    protected override Action<Graphics>? GetTransparentMaterialPaint(Rectangle bounds) =>
        Control is (GroupBox { BackColor.A: 0, BackgroundImage: null } or ButtonBase or TabControl) && HasExposedMaterial(Control.Parent)
            ? graphics => Draw(graphics, bounds, composited: true) : null;

    internal static bool HasExposedMaterial(Control? parent) => parent switch
    {
        GroupBox { BackColor.A: 0, BackgroundImage: null } group when Installed.TryGetValue(group, out var chrome) && chrome is RibbonContentChrome { HandlesPaint: true } &&
            RibbonBackdropBuffer.SupportsSize(group.ClientSize) => HasExposedMaterial(group.Parent),
        _ => RibbonContentMaterialBackground.HasMaterialBehind(parent)
    };

    protected override void Draw(Graphics graphics, Rectangle bounds) => Draw(graphics, bounds, composited: false);

    private void Draw(Graphics graphics, Rectangle bounds, bool composited)
    {
        var theme = _appearance.Theme;
        var context = new RibbonPaintContext(graphics, bounds, theme, Control.Font, Control.DeviceDpi)
            { RightToLeft = Control.RightToLeft == RightToLeft.Yes, CompositedText = composited };
        switch (Control)
        {
            case TabControl tabs: DrawTabs(context, tabs); break;
            case GroupBox group: DrawGroup(context, group); break;
            case ButtonBase toggle when toggle is CheckBox or RadioButton: DrawToggle(context, toggle); break;
            case Button button: DrawButton(context, button); break;
        }
    }

    private void DrawTabs(RibbonPaintContext context, TabControl tabs)
    {
        var graphics = context.Graphics;
        var theme = context.Theme;
        if (!context.CompositedText) DrawSurround(graphics, context.Bounds, _appearance.BackgroundColor);
        if (tabs.TabCount == 0) return;

        bool mirrored = context.RightToLeft && tabs.RightToLeftLayout;
        var page = PhysicalBounds(Rectangle.Inflate(tabs.DisplayRectangle, 3, 3));
        var style = theme.ContentTabs;
        var background = new RibbonFill(_appearance.BackgroundColor);
        int hotIndex = tabs.Enabled ? HotTabIndex(tabs, _tabPointer) : -1;
        if (style is null)
        {
            var selected = tabs.SelectedIndex >= 0 ? HeaderBounds(tabs.SelectedIndex) : Rectangle.Empty;
            var connection = new Rectangle(selected.Left + 1, page.Top, Math.Max(0, selected.Width - 2), page.Height);
            RibbonContentTheming.DrawFrame(_renderer, context with { Bounds = page, HeaderBodyConnectionBounds = connection }, background, theme.Border);
        }
        else
        {
            // The raised tab covers the page rule itself. The ribbon's selected
            // gradient ends in a different color from this native TabPage.
            _renderer.PaintRounded(context with { Bounds = page }, 0, background, style.Border);
        }
        for (int index = 0; index < tabs.TabCount; index++)
            if (index != tabs.SelectedIndex) DrawHeader(index);
        if (tabs.SelectedIndex >= 0) DrawHeader(tabs.SelectedIndex);

        void DrawHeader(int index)
        {
            var header = HeaderBounds(index);
            if (header.Width <= 0 || header.Height <= 0) return;
            bool active = index == tabs.SelectedIndex;
            bool hot = !active && index == hotIndex;
            var fill = hot ? style?.Hover ?? theme.HeaderHover ?? theme.Hover : active ? background : style?.Idle ?? background;
            if (style is not null)
                style.Draw(_renderer, context with { Bounds = header }, fill, active);
            else
            {
                var border = hot && theme.HeaderAppearance is { FilledHoverBorderColor.IsEmpty: false } appearance ?
                    appearance.FilledHoverBorderColor : theme.Border;
                RibbonContentTheming.DrawFrame(_renderer, context with { Bounds = header, IsBottomEdgeConnected = active }, fill, border);
            }
            var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            if (context.RightToLeft) flags |= TextFormatFlags.RightToLeft;
            var ink = !tabs.Enabled ? theme.DisabledForeground : hot ? RibbonContentTheming.StateInk(fill, _appearance.BackgroundColor)
                : active ? _appearance.Foreground : theme.SecondaryText;
            if (context.CompositedText) _renderer.DrawText(context with { Bounds = header }, tabs.TabPages[index].Text, ink, flags);
            else TextRenderer.DrawText(graphics, tabs.TabPages[index].Text, tabs.Font, header, ink, flags);
            if (active && tabs.Focused && KeyboardCuesVisible(tabs, focus: true))
                DrawFocus(context, Rectangle.Inflate(header, -3, -3));
        }

        Rectangle HeaderBounds(int index)
        {
            var tab = PhysicalBounds(tabs.GetTabRect(index));
            if (style is not null) return style.HeaderBounds(tab, page, index == tabs.SelectedIndex, context.DeviceDpi);
            tab.Inflate(-1, -1);
            int bottom = index == tabs.SelectedIndex ? page.Top : Math.Min(tab.Bottom, page.Top - 2);
            return Rectangle.FromLTRB(tab.Left, tab.Top, tab.Right, bottom);
        }

        Rectangle PhysicalBounds(Rectangle bounds) => mirrored ? RibbonDirection.Mirror(bounds, context.Bounds) : bounds;
    }

    private void DrawGroup(RibbonPaintContext context, GroupBox group)
    {
        var graphics = context.Graphics;
        if (!context.CompositedText) DrawSurround(graphics, context.Bounds, _appearance.BackgroundColor);
        var frame = context with { Bounds = Rectangle.FromLTRB(0, group.Font.Height / 2, group.Width, group.Height) };
        var border = context.Theme.ContentGroupBorderColor.IsEmpty ? context.Theme.Border : context.Theme.ContentGroupBorderColor;
        var flags = TextFlags(group, context.RightToLeft);
        int inset = RibbonLayoutEngine.Scale(8, group.DeviceDpi);
        int width = group.Text.Length == 0 ? 0 : Math.Clamp(TextRenderer.MeasureText(group.Text, group.Font, Size.Empty, flags).Width, 0, Math.Max(0, group.Width - 2 * inset));
        var title = context.Directional(new(inset, 0, width, group.Font.Height));
        var ink = group.Enabled ? group.ForeColor : context.Theme.DisabledForeground;
        // Leave the caption gap over the same background as the rest of the group.
        var state = graphics.Save();
        try
        {
            if (width > 0) graphics.ExcludeClip(title);
            RibbonContentTheming.DrawFrame(_renderer, frame, new(Color.Transparent), border);
        }
        finally { graphics.Restore(state); }
        if (width == 0) return;
        if (context.CompositedText)
            _renderer.DrawText(context with { Bounds = title }, group.Text, ink, flags);
        else TextRenderer.DrawText(graphics, group.Text, group.Font, title, ink, flags);
    }

    private void DrawToggle(RibbonPaintContext context, ButtonBase toggle)
    {
        if (!context.CompositedText) DrawSurround(context.Graphics, context.Bounds,
            toggle.BackColor.A == 255 ? toggle.BackColor : _appearance.BackgroundColor);
        var flags = TextFlags(toggle, context.RightToLeft) | TextFormatFlags.NoPadding;
        int labelWidth = TextRenderer.MeasureText(toggle.Text, toggle.Font, Size.Empty, flags).Width;
        int S(int logical) => RibbonLayoutEngine.Scale(logical, context.DeviceDpi);
        bool checkbox = toggle is CheckBox;
        var padding = checkbox ? toggle.Padding : Padding.Empty;
        var content = new Rectangle(padding.Left, padding.Top, Math.Max(0, context.Bounds.Width - padding.Horizontal), Math.Max(0, context.Bounds.Height - padding.Vertical));
        int preferredSize = Math.Min(content.Height, S(16));
        int inset = S(2);
        int available = content.Width - labelWidth;
        if (checkbox) available = Math.Max(available, inset + preferredSize + S(3));
        int textOffset = Math.Clamp(available, 0, Math.Min(content.Width, inset + preferredSize + S(checkbox ? 5 : 7)));
        int size = Math.Min(preferredSize, Math.Max(0, textOffset - inset - S(3)));
        var layout = context with { Bounds = content };
        var glyph = layout.Directional(new(content.Left + inset, content.Top + (content.Height - size) / 2, size, size));
        var text = layout.Directional(new(content.Left + textOffset, content.Top, content.Width - textOffset, content.Height));
        if (size > 0)
        {
            var indicator = context with { Bounds = glyph, Hot = _hot, Focused = toggle.Focused };
            if (toggle is CheckBox check)
                RibbonCommandContentRenderer.DrawHostedCheck(_renderer, indicator with { Pressed = _pressed }, check.CheckState, check.Enabled);
            else if (toggle is RadioButton radio)
                RibbonContentTheming.DrawRadioIndicator(_renderer, indicator, radio.Checked, radio.Enabled);
        }
        if (checkbox && toggle.AutoEllipsis) flags |= TextFormatFlags.EndEllipsis;
        var ink = toggle.Enabled ? toggle.ForeColor : context.Theme.DisabledForeground;
        if (context.CompositedText) _renderer.DrawText(context with { Bounds = text }, toggle.Text, ink, flags);
        else TextRenderer.DrawText(context.Graphics, toggle.Text, toggle.Font, text, ink, context.RightToLeft ? flags | TextFormatFlags.Right : flags);
        if (toggle.Focused && KeyboardCuesVisible(toggle, focus: true) && text is { Width: > 0, Height: > 0 })
            DrawFocus(context, text);
    }

    private void DrawButton(RibbonPaintContext context, Button button)
    {
        if (!context.CompositedText) DrawSurround(context.Graphics, context.Bounds, _appearance.BackgroundColor);
        var theme = context.Theme;
        var options = theme.OptionsAppearance;
        var fill = !button.Enabled ? options?.ButtonDisabledBackground : _pressed ? options?.ButtonPressedBackground ?? theme.Pressed
            : _hot ? options?.ButtonHoverBackground ?? theme.Hover : options?.ButtonBackground;
        var border = options is { ButtonBorderColor.IsEmpty: false } ? options.ButtonBorderColor : theme.EditorBorderColor;
        if (options?.ButtonBevel is { } bevel)
        {
            if (!button.Enabled && !options.ButtonDisabledBorderColor.IsEmpty) border = options.ButtonDisabledBorderColor;
            _renderer.PaintContentAction(context with { Hot = button.Enabled && _hot, Pressed = button.Enabled && _pressed,
                Focused = button.Enabled && button.Focused }, bevel, fill ?? new(theme.EditorColor), border);
        }
        else RibbonContentTheming.DrawFrame(_renderer, context, fill ?? new(theme.EditorColor), border, theme.OptionsButtonCornerRadius);
        var ink = button.Enabled ? _appearance.Foreground : theme.DisabledForeground;
        var flags = TextFlags(button, context.RightToLeft) | TextFormatFlags.HorizontalCenter;
        if (context.CompositedText) _renderer.DrawText(context, button.Text, ink, flags);
        else TextRenderer.DrawText(context.Graphics, button.Text, button.Font, context.Bounds, ink, flags);
        if (button.Focused && KeyboardCuesVisible(button, focus: true))
            DrawFocus(context, Rectangle.Inflate(context.Bounds, -3, -3));
    }

    private void DrawFocus(RibbonPaintContext context, Rectangle bounds)
    {
        if (context.CompositedText) _renderer.DrawFocus(context with { Bounds = bounds });
        else ControlPaint.DrawFocusRectangle(context.Graphics, bounds);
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
