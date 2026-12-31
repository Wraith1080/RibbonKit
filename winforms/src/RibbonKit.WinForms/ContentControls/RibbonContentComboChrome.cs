using System.ComponentModel;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

internal sealed class RibbonContentComboChrome : RibbonContentChromeWindow, IRibbonContentChrome
{
    private readonly ComboBox _combo;
    private readonly RibbonRenderer _renderer = new();
    private readonly RibbonContentEditorShape _shape;
    private RibbonTheme _theme = RibbonThemes.Office2024Light;
    private NativeListPlacement? _listPlacement;
    private RibbonBackdropBuffer? _materialEditBuffer;
    private bool _hot, _ownsSelectionDrawMode;

    internal RibbonContentComboChrome(ComboBox combo) : base(combo)
    {
        _combo = combo;
        _shape = new(combo);
        combo.DrawItem += DrawItem;
        combo.DropDown += OpenList;
        combo.DropDownClosed += CloseList;
        combo.HandleDestroyed += CloseList;
        combo.HandleDestroyed += (_, _) => { _hot = false; ReleaseMaterialEditBuffer(); };
        combo.Disposed += (_, _) => _renderer.Dispose();
        combo.SelectedIndexChanged += Invalidate;
        combo.DropDownStyleChanged += (_, _) => PrepareChrome();
        combo.HandleCreated += (_, _) => UpdateShape();
        combo.SizeChanged += (_, _) => UpdateShape();
        combo.DpiChangedAfterParent += (_, _) => UpdateShape();
        combo.SystemColorsChanged += (_, _) => UpdateShape();
        combo.ParentChanged += (_, _) => UpdateShape();
        combo.GotFocus += Invalidate;
        combo.LostFocus += Invalidate;
        combo.MouseMove += (_, e) => SetHot(combo.ClientRectangle.Contains(e.Location));
        combo.MouseLeave += (_, _) => SetHot(false);
        combo.VisibleChanged += (_, _) => { if (!combo.Visible) SetHot(false); };
        combo.EnabledChanged += (_, _) => { if (!combo.Enabled) SetHot(false); };
    }

    public void SetAppearance(RibbonContentAppearance appearance)
    {
        _theme = appearance.Theme;
        PrepareChrome();
    }

    private bool Editable => _combo.DropDownStyle == ComboBoxStyle.DropDown;
    private bool OwnsDrawMode => _ownsSelectionDrawMode && _combo.DrawMode == DrawMode.OwnerDrawFixed;

    protected override bool HandlesPaint => base.HandlesPaint && (_combo.DropDownStyle switch
    {
        ComboBoxStyle.DropDownList => OwnsDrawMode,
        ComboBoxStyle.DropDown => _combo.DrawMode == DrawMode.Normal || OwnsDrawMode,
        _ => false
    });

    protected override Rectangle NativeChildBounds => Editable ? ComboBoxNative.EditBounds(_combo) : Rectangle.Empty;

    private void PrepareChrome()
    {
        if (_combo is { DropDownStyle: ComboBoxStyle.DropDownList, DrawMode: DrawMode.Normal })
        {
            _ownsSelectionDrawMode = true;
            _combo.DrawMode = DrawMode.OwnerDrawFixed;
        }
        if (Editable && HandlesPaint) RibbonContentEditorOpacity.Attach(_combo);
        else RibbonContentEditorOpacity.Refresh(_combo);
        UpdateShape();
        _combo.Invalidate();
    }

    private void UpdateShape()
    {
        int radius = 0;
        if (HandlesPaint && DrawFieldBorder && _combo.IsHandleCreated)
        {
            radius = RibbonLayoutEngine.Scale(_theme.EditorAppearance?.CornerRadius ?? _theme.CornerRadius, _combo.DeviceDpi);
            var edit = NativeChildBounds;
            if (!edit.IsEmpty)
            {
                int inset = Math.Min(Math.Min(edit.Left, _combo.ClientSize.Width - edit.Right),
                    Math.Min(edit.Top, _combo.ClientSize.Height - edit.Bottom));
                radius = Math.Min(radius, 3 * Math.Max(0, inset));
            }
        }
        _shape.Update(radius);
    }

    protected override void WndProc(ref Message message)
    {
        base.WndProc(ref message);
        if (message.Msg is 0x18 or 0x47) RibbonContentEditorOpacity.Refresh(_combo);
    }

    private bool DrawFieldBorder => _combo.Parent is not RibbonContentFrame;
    private Color FieldBackground => !_combo.Enabled && _theme.EditorBevel is not null
        && _combo.BackColor == _theme.EditorColor && _combo.DataBindings[nameof(Control.BackColor)] is null
        ? _theme.EditorBackgroundFor(false) : _combo.BackColor;
    private int ButtonWidth => Math.Min(_combo.ClientSize.Width, SystemInformation.GetVerticalScrollBarWidthForDpi(_combo.DeviceDpi));

    private void Invalidate(object? sender, EventArgs e) => _combo.Invalidate();

    private void SetHot(bool hot)
    {
        if (_hot == hot) return;
        _hot = hot;
        if (HandlesPaint) _combo.Invalidate();
    }

    protected override void Draw(Graphics graphics, Rectangle bounds)
    {
        var background = FieldBackground;
        graphics.Clear(background);
        bool open = _combo.Enabled && _combo.DroppedDown;
        bool hot = _combo.Enabled && _hot;
        if (DrawFieldBorder)
        {
            var border = RibbonContentTheming.FieldBorder(_theme, _combo.ForeColor, _combo.Enabled && (_combo.ContainsFocus || open), hot);
            int radius = _shape.Radius;
            _renderer.PaintRounded(new(graphics, bounds, _theme, _combo.Font, _combo.DeviceDpi),
                radius, new(background), border, opaqueWindowEdge: radius > 0);
        }

        bool rtl = _combo.RightToLeft == RightToLeft.Yes;
        int width = ButtonWidth;
        int x = rtl ? width / 2 : bounds.Width - (width + 1) / 2;
        int y = bounds.Height / 2;
        int halfChevron = Math.Max(2, _combo.DeviceDpi * 3 / 96);
        var color = _combo.Enabled ? _combo.ForeColor : _theme.DisabledForeground;
        int inset = DrawFieldBorder ? 1 : 0;
        var slot = Rectangle.FromLTRB(rtl ? inset : bounds.Width - width, inset,
            rtl ? width : bounds.Width - inset, bounds.Height - inset);
        var context = new RibbonPaintContext(graphics, slot, _theme, _combo.Font, _combo.DeviceDpi, Hot: hot, Pressed: open);
        var arrowInk = _theme.EditorBevel is { } bevel
            ? bevel.DrawComboButton(_renderer, context, _combo.Enabled)
            : RibbonContentTheming.PaintEditorButton(_renderer, context, background, _combo.ForeColor, _combo.Enabled);
        using var arrow = new Pen(arrowInk);
        graphics.DrawLines(arrow, new Point[] { new(x - halfChevron, y - 1), new(x, y + 2), new(x + halfChevron, y - 1) });
        if (!Editable) DrawChoice(graphics, _combo.GetItemText(_combo.SelectedItem), FieldTextBounds(), color, padded: DrawFieldBorder);
    }

    private void DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (!OwnsDrawMode || _combo.DropDownStyle == ComboBoxStyle.Simple) return;
        bool highContrast = SystemInformation.HighContrast;
        bool hasValue = e.Index >= 0 && e.Index < _combo.Items.Count;
        if (!Editable && HandlesPaint && e.State.HasFlag(DrawItemState.ComboBoxEdit) && e.Bounds.Width > 0 && e.Bounds.Height > 0)
        {
            // The native combo can send this outside WM_PAINT while opening.
            var text = FieldTextBounds();
            text.Offset(-e.Bounds.X, -e.Bounds.Y);
            var item = hasValue ? _combo.Items[e.Index] : _combo.SelectedItem;
            var ink = _combo.Enabled ? _combo.ForeColor : _theme.DisabledForeground;
            void DrawSelection(Graphics graphics)
            {
                graphics.ResetTransform();
                graphics.Clear(FieldBackground);
                DrawChoice(graphics, _combo.GetItemText(item), text, ink, padded: DrawFieldBorder);
            }

            if (_combo.FindForm() is RibbonForm { HasWindowBackdrop: true } host && RibbonBackdropBuffer.SupportsSize(e.Bounds.Size))
            {
                try
                {
                    (_materialEditBuffer ??= new()).Paint(e.Graphics, e.Bounds.Size, e.Bounds.Height, Color.Transparent,
                        DrawSelection, opaque: true, origin: e.Bounds.Location);
                    return;
                }
                catch (Exception error) when (error is Win32Exception or ExternalException) { host.BackdropPaintFailed(error); }
            }
            ReleaseMaterialEditBuffer();
            using var buffer = BufferedGraphicsManager.Current.Allocate(e.Graphics, e.Bounds);
            DrawSelection(buffer.Graphics);
            buffer.Render(e.Graphics);
            return;
        }

        bool selected = e.State.HasFlag(DrawItemState.Selected);
        bool solid = !highContrast && _theme.SolidItemHighlight;
        var highlight = solid ? _theme.Accent : SystemColors.Highlight;
        using var background = new SolidBrush(selected ? highlight : highContrast ? SystemColors.Window : _combo.BackColor);
        e.Graphics.FillRectangle(background, e.Bounds);
        if (hasValue)
            DrawChoice(e.Graphics, _combo.GetItemText(_combo.Items[e.Index]), e.Bounds,
                selected ? solid ? RibbonForm.Contrast(highlight) : SystemColors.HighlightText : highContrast ? SystemColors.WindowText : _combo.ForeColor);
        e.DrawFocusRectangle();
    }

    private void ReleaseMaterialEditBuffer()
    {
        _materialEditBuffer?.Dispose();
        _materialEditBuffer = null;
    }

    private Rectangle FieldTextBounds()
    {
        int inset = DrawFieldBorder ? 1 : 0;
        return new(_combo.RightToLeft == RightToLeft.Yes ? ButtonWidth : inset, 1,
            Math.Max(0, _combo.ClientSize.Width - ButtonWidth - inset), Math.Max(0, _combo.ClientSize.Height - 2));
    }

    private void DrawChoice(Graphics graphics, string? text, Rectangle bounds, Color ink, bool padded = true)
    {
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping;
        if (!padded) flags |= TextFormatFlags.NoPadding;
        if (_combo.RightToLeft == RightToLeft.Yes) flags |= TextFormatFlags.Right | TextFormatFlags.RightToLeft;
        TextRenderer.DrawText(graphics, text, _combo.Font, bounds, ink, flags);
    }

    private void OpenList(object? sender, EventArgs e)
    {
        if (!HandlesPaint) return;
        _combo.Invalidate();
        if (_combo.Parent is not RibbonContentFrame frame) return;
        nint list = ComboBoxNative.ListHandle(_combo);
        if (list == 0) return;
        _listPlacement ??= new(_combo);
        _listPlacement.Attach(list, frame.RectangleToScreen(frame.ClientRectangle));
    }

    private void CloseList(object? sender, EventArgs e)
    {
        _listPlacement?.ReleaseHandle();
        _combo.Invalidate();
    }

    private sealed class NativeListPlacement(ComboBox combo) : NativeWindow
    {
        private Rectangle _frame;

        internal void Attach(nint list, Rectangle frame)
        {
            if (Handle != list) { ReleaseHandle(); AssignHandle(list); }
            _frame = frame;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0046) // WM_WINDOWPOSCHANGING
            {
                var position = Marshal.PtrToStructure<RibbonContentWindowPosition>(m.LParam);
                if ((position.Flags & 0x0002) == 0 && position.Height > 0) // SWP_NOMOVE
                {
                    var workArea = Screen.FromControl(combo).WorkingArea;
                    int origin = combo.PointToScreen(Point.Empty).Y;
                    int y = position.Y >= origin ? Math.Max(position.Y, _frame.Bottom) : Math.Min(position.Y, _frame.Top - position.Height);
                    if (y != position.Y && y >= workArea.Top && y + position.Height <= workArea.Bottom)
                    {
                        position.Y = y;
                        Marshal.StructureToPtr(position, m.LParam, false);
                    }
                }
            }
            base.WndProc(ref m);
        }
    }

}
