using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// The stock spin child still owns the mouse, keyboard, repeat and validation.
internal sealed class RibbonContentNumericChrome : RibbonContentChromeWindow, IRibbonContentChrome
{
    private readonly NumericUpDown _number;
    private readonly TextBox _edit;
    private readonly RibbonRenderer _renderer = new();
    private RibbonTheme _theme;
    private bool _arranging;
    private bool? _hotUp, _pressedUp;

    internal static RibbonContentNumericChrome? TryCreate(NumericUpDown number, RibbonContentAppearance appearance)
    {
        if (number.Controls.Count != 2 || number.Controls.OfType<TextBox>().FirstOrDefault() is not { } edit) return null;
        var buttons = ReferenceEquals(number.Controls[0], edit) ? number.Controls[1] : number.Controls[0];
        return new(number, edit, buttons, appearance.Theme);
    }

    private RibbonContentNumericChrome(NumericUpDown number, TextBox edit, Control buttons, RibbonTheme theme) : base(buttons)
    {
        _number = number;
        _edit = edit;
        _theme = theme;
        _ = new EditorWell(number);
        _ = new EditorPlacement(this, edit);
        number.Layout += (_, _) => Arrange();
        number.RightToLeftChanged += (_, _) => Arrange();
        number.HandleCreated += (_, _) => Arrange();
        number.Disposed += (_, _) => _renderer.Dispose();
        edit.SizeChanged += (_, _) => Arrange();
        buttons.HandleDestroyed += (_, _) => _hotUp = _pressedUp = null;
    }

    public void SetAppearance(RibbonContentAppearance appearance)
    {
        _theme = appearance.Theme;
        Arrange();
        Control.Invalidate();
    }

    private void Arrange()
    {
        if (_arranging || _number.IsDisposed || SystemInformation.HighContrast) return;
        _arranging = true;
        try
        {
            var editor = EditorBounds;
            int buttonWidth = _number.ClientSize.Width - editor.Width;
            int height = _number.ClientSize.Height;
            _edit.Bounds = editor;
            Control.Bounds = new(editor.Left == 0 ? editor.Right : 0, 0, buttonWidth, height);
        }
        finally { _arranging = false; }
    }

    private Rectangle EditorBounds
    {
        get
        {
            var size = _number.ClientSize;
            int buttonWidth = Math.Min(size.Width / 2, RibbonLayoutEngine.Scale(23, _number.DeviceDpi));
            int height = Math.Min(size.Height, _edit.PreferredHeight);
            bool left = (_number.UpDownAlign == LeftRightAlignment.Left) != (_number.RightToLeft == RightToLeft.Yes);
            return new(left ? buttonWidth : 0, (size.Height - height) / 2, size.Width - buttonWidth, height);
        }
    }

    protected override void WndProc(ref Message message)
    {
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
        base.WndProc(ref message);
    }

    protected override void Draw(Graphics graphics, Rectangle bounds)
    {
        int half = bounds.Height / 2;
        DrawHalf(new(0, 0, bounds.Width, half), up: true);
        DrawHalf(new(0, half, bounds.Width, bounds.Height - half), up: false);

        void DrawHalf(Rectangle slot, bool up)
        {
            var context = new RibbonPaintContext(graphics, slot, _theme, _number.Font, _number.DeviceDpi)
            {
                Hot = _hotUp == up && _pressedUp is null,
                Pressed = _hotUp == up && _pressedUp == up
            };
            RibbonContentTheming.DrawSpinButton(_renderer, context, up, _number.Enabled);
        }
    }

    // The centered borderless EDIT leaves narrow strips of the parent exposed.
    private sealed class EditorWell(NumericUpDown editor) : RibbonContentChromeWindow(editor)
    {
        protected override bool HandlesPaint => base.HandlesPaint && editor.BorderStyle == BorderStyle.None;
        protected override void Draw(Graphics graphics, Rectangle bounds) => graphics.Clear(editor.BackColor);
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
            if (message.Msg == 0x0046 && !SystemInformation.HighContrast) // WM_WINDOWPOSCHANGING
            {
                var position = Marshal.PtrToStructure<RibbonContentWindowPosition>(message.LParam);
                var bounds = _owner.EditorBounds;
                if ((position.Flags & 2) == 0) { position.X = bounds.X; position.Y = bounds.Y; }
                if ((position.Flags & 1) == 0) { position.Width = bounds.Width; position.Height = bounds.Height; }
                Marshal.StructureToPtr(position, message.LParam, false);
            }
            base.WndProc(ref message);
        }
    }
}
