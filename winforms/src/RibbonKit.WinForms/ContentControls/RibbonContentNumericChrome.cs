using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// The stock spin child still owns the mouse, keyboard, repeat and validation.
internal sealed class RibbonContentNumericChrome : RibbonContentChromeWindow, IRibbonContentChrome
{
    private readonly NumericUpDown _number;
    private readonly TextBox _edit;
    private readonly RibbonRenderer _renderer = new();
    private RibbonContentAppearance _appearance;
    private bool _arranging, _hotEdit;
    private bool? _hotUp, _pressedUp;

    internal static RibbonContentNumericChrome? TryCreate(NumericUpDown number, RibbonContentAppearance appearance)
    {
        if (number.Controls.Count != 2 || number.Controls.OfType<TextBox>().FirstOrDefault() is not { } edit) return null;
        var buttons = ReferenceEquals(number.Controls[0], edit) ? number.Controls[1] : number.Controls[0];
        return new(number, edit, buttons, appearance);
    }

    private RibbonContentNumericChrome(NumericUpDown number, TextBox edit, Control buttons, RibbonContentAppearance appearance) : base(buttons)
    {
        _number = number;
        _edit = edit;
        _appearance = appearance;
        _ = new EditorWell(this);
        _ = new EditorPlacement(this, edit);
        RibbonContentEditorOpacity.Attach(edit);
        number.Layout += (_, _) => Arrange();
        number.RightToLeftChanged += (_, _) => Arrange();
        number.HandleCreated += (_, _) => Arrange();
        number.DpiChangedAfterParent += (_, _) => Arrange();
        number.ParentChanged += (_, _) => { Arrange(); RibbonContentEditorOpacity.Refresh(edit); };
        number.Enter += (_, _) => InvalidateFrame();
        number.Leave += (_, _) => InvalidateFrame();
        number.EnabledChanged += (_, _) => InvalidateFrame();
        number.Disposed += (_, _) => _renderer.Dispose();
        edit.SizeChanged += (_, _) => Arrange();
        edit.MouseEnter += (_, _) => SetEditHot(true);
        edit.MouseLeave += (_, _) => SetEditHot(false);
        edit.HandleDestroyed += (_, _) => _hotEdit = false;
        buttons.HandleDestroyed += (_, _) => _hotUp = _pressedUp = null;
    }

    public void SetAppearance(RibbonContentAppearance appearance)
    {
        _appearance = appearance;
        Arrange();
        _number.Invalidate();
        Control.Invalidate();
    }

    private void Arrange()
    {
        if (_arranging || _number.IsDisposed || SystemInformation.HighContrast) return;
        _arranging = true;
        try
        {
            _edit.Bounds = ChildBounds(buttons: false);
            Control.Bounds = ChildBounds(buttons: true);
        }
        finally { _arranging = false; }
    }

    private bool DrawFieldBorder => _number.BorderStyle != BorderStyle.None && _number.Parent is not RibbonContentFrame;
    private bool Hot => _hotEdit || _hotUp.HasValue;

    private Rectangle ChildBounds(bool buttons)
    {
        var area = _number.ClientRectangle;
        if (DrawFieldBorder)
        {
            int inset = Math.Min(Math.Min(area.Width, area.Height) / 2, RibbonLayoutEngine.Scale(2, _number.DeviceDpi));
            area.Inflate(-inset, -inset);
        }
        int buttonWidth = Math.Min(area.Width / 2, RibbonLayoutEngine.Scale(23, _number.DeviceDpi));
        bool left = (_number.UpDownAlign == LeftRightAlignment.Left) != (_number.RightToLeft == RightToLeft.Yes);
        if (buttons) return new(left ? area.Left : area.Right - buttonWidth, area.Top, buttonWidth, area.Height);
        int height = Math.Min(area.Height, _edit.PreferredHeight);
        return new(left ? area.Left + buttonWidth : area.Left, area.Top + (area.Height - height) / 2, area.Width - buttonWidth, height);
    }

    private void InvalidateFrame()
    {
        if (DrawFieldBorder) _number.Invalidate();
    }

    private void SetEditHot(bool hot)
    {
        if (_hotEdit == hot) return;
        _hotEdit = hot;
        InvalidateFrame();
    }

    private void PositionChild(ref Message message, bool buttons)
    {
        if (message.Msg != 0x0046 || SystemInformation.HighContrast) return; // WM_WINDOWPOSCHANGING
        var position = Marshal.PtrToStructure<RibbonContentWindowPosition>(message.LParam);
        var bounds = ChildBounds(buttons);
        if ((position.Flags & 2) == 0) { position.X = bounds.X; position.Y = bounds.Y; }
        if ((position.Flags & 1) == 0) { position.Width = bounds.Width; position.Height = bounds.Height; }
        Marshal.StructureToPtr(position, message.LParam, false);
    }

    protected override void WndProc(ref Message message)
    {
        PositionChild(ref message, buttons: true);
        const int mouseMove = 0x0200, buttonDown = 0x0201, buttonUp = 0x0202, captureChanged = 0x0215, mouseLeave = 0x02A3;
        var previous = (_hotUp, _pressedUp);
        if (message.Msg is mouseMove or buttonDown)
        {
            var pointer = new Point(unchecked((short)message.LParam), unchecked((short)(message.LParam.ToInt64() >> 16)));
            _hotUp = Control.ClientRectangle.Contains(pointer) ? pointer.Y < Control.Height / 2 : null;
            if (message.Msg == buttonDown) _pressedUp = _hotUp;
        }
        else if (message.Msg is buttonUp or captureChanged) _pressedUp = null;
        else if (message.Msg == mouseLeave) _hotUp = null;
        if (previous != (_hotUp, _pressedUp)) Control.Invalidate();
        if (previous._hotUp.HasValue != _hotUp.HasValue) InvalidateFrame();
        base.WndProc(ref message);
    }

    protected override void Draw(Graphics graphics, Rectangle bounds)
    {
        int half = bounds.Height / 2;
        DrawHalf(new(0, 0, bounds.Width, half), up: true);
        DrawHalf(new(0, half, bounds.Width, bounds.Height - half), up: false);

        void DrawHalf(Rectangle slot, bool up)
        {
            var context = new RibbonPaintContext(graphics, slot, _appearance.Theme, _number.Font, _number.DeviceDpi)
            {
                Hot = _hotUp == up && _pressedUp is null,
                Pressed = _hotUp == up && _pressedUp == up
            };
            RibbonContentTheming.DrawSpinButton(_renderer, context, up, _number.Enabled);
        }
    }

    // The parent owns the frame while the two native child windows own input.
    private sealed class EditorWell(RibbonContentNumericChrome owner) : RibbonContentChromeWindow(owner._number)
    {
        protected override Action<Graphics>? GetTransparentMaterialPaint(Rectangle bounds) =>
            owner.DrawFieldBorder && RibbonContentChrome.HasExposedMaterial(Control.Parent)
                ? graphics => Draw(graphics, bounds, transparent: true) : null;

        protected override void Draw(Graphics graphics, Rectangle bounds) => Draw(graphics, bounds, transparent: false);

        private void Draw(Graphics graphics, Rectangle bounds, bool transparent)
        {
            if (!owner.DrawFieldBorder) { graphics.Clear(Control.BackColor); return; }
            if (!transparent) DrawSurround(graphics, bounds, owner._appearance.BackgroundColor);
            var theme = owner._appearance.Theme;
            var border = RibbonContentTheming.FieldBorder(theme, Control.ForeColor,
                Control.Enabled && Control.ContainsFocus, Control.Enabled && owner.Hot);
            var context = new RibbonPaintContext(graphics, bounds, theme, Control.Font, Control.DeviceDpi);
            RibbonContentTheming.DrawFrame(owner._renderer, context, new(Control.BackColor), border, theme.EditorAppearance?.CornerRadius);
        }
    }

    // UpDownBase can resize its EDIT synchronously back to the stock gutter
    // while adjusting its buttons. Use the same gutter for the native resize.
    private sealed class EditorPlacement : NativeWindow
    {
        private readonly RibbonContentNumericChrome _owner;

        internal EditorPlacement(RibbonContentNumericChrome owner, TextBox edit)
        {
            _owner = owner;
            edit.HandleCreated += (_, _) => { AssignHandle(edit.Handle); owner.Arrange(); };
            edit.HandleDestroyed += (_, _) => ReleaseHandle();
            if (edit.IsHandleCreated) AssignHandle(edit.Handle);
        }

        protected override void WndProc(ref Message message)
        {
            _owner.PositionChild(ref message, buttons: false);
            base.WndProc(ref message);
        }
    }
}
