using System.ComponentModel;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

/// <summary>Hosts a native list, tree or multiline editor with a palette-painted vertical scrollbar.</summary>
public sealed class RibbonThemedScrollHost : UserControl, IRibbonAppearanceAware
{
    private const int VerticalBar = 1, VerticalScrollObject = -5, WindowStyleIndex = -16;
    private const int ScrollRangeAndPosition = 7, InvisibleBar = 0x8000;
    private const int HorizontalScrollStyle = 0x00100000, EditLineScrollMessage = 0x00B6;
    private readonly Panel _viewport = new();
    private readonly Control _content;
    private readonly ScrollObserver _observer;
    private readonly ScrollRail _rail;
    private RibbonTheme _theme = RibbonThemes.Office2024Light;
    private bool _refreshPending;
    private bool _arranging;

    /// <summary>Adopts an unparented ListBox, CheckedListBox, TreeView, ListView or TextBox. The host owns the control and its layout.</summary>
    public RibbonThemedScrollHost(Control content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Parent is not null || content.IsDisposed || content is not (ListBox or TreeView or ListView or TextBox))
            throw new ArgumentException("Supply an unparented native list, tree or text box.", nameof(content));

        _content = content;
        _observer = new(this);
        _rail = new ScrollRail(this) { Visible = false };
        content.Dock = DockStyle.None;
        content.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        switch (content)
        {
            case ListBox list: list.BorderStyle = BorderStyle.None; list.IntegralHeight = false; break;
            case TreeView tree: tree.BorderStyle = BorderStyle.None; break;
            case ListView list: list.BorderStyle = BorderStyle.None; break;
            case TextBox text: text.BorderStyle = BorderStyle.None; break;
        }
        content.HandleCreated += AttachObserver;
        content.HandleDestroyed += DetachObserver;
        _viewport.Controls.Add(content);
        Controls.AddRange([_viewport, _rail]);
        if (content.IsHandleCreated) AttachObserver(content, EventArgs.Empty);
        ApplyColors();
    }

    /// <summary>Gets the owned native control for editing, binding and selection. Use the wrapper for layout.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control Content => _content;

    /// <summary>Gets or sets the palette for the list and its scrollbar. Standard system chrome remains available in high contrast.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonTheme Theme
    {
        get => _theme;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(_theme, value)) return;
            _theme = value;
            ApplyColors();
        }
    }

    /// <inheritdoc />
    public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance)
    {
        ArgumentNullException.ThrowIfNull(appearance);
        Theme = appearance.Theme;
    }

    /// <inheritdoc />
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_rail is not null) RefreshViewport();
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ScheduleRefresh();
    }

    /// <inheritdoc />
    protected override void OnSystemColorsChanged(EventArgs e)
    {
        base.OnSystemColorsChanged(e);
        if (_rail is not null) ApplyColors();
    }

    private void ApplyColors()
    {
        bool highContrast = SystemInformation.HighContrast;
        var fill = _content is TextBox ? _theme.EditorColor : RibbonContentTheming.ListBackground(_theme);
        RibbonContentTheming.SetColors(_content, highContrast ? SystemColors.Window : fill,
            highContrast ? SystemColors.WindowText : _theme.EditorTextColor);
        _viewport.BackColor = _content.BackColor;
        Parent?.Invalidate();
        _rail.Invalidate();
        ScheduleRefresh();
    }

    private void ScheduleRefresh()
    {
        if (_refreshPending || !IsHandleCreated || IsDisposed || Disposing) return;
        _refreshPending = true;
        BeginInvoke(() =>
        {
            _refreshPending = false;
            RefreshViewport();
        });
    }

    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        _refreshPending = false;
        base.OnHandleDestroyed(e);
    }

    private void RefreshViewport()
    {
        if (_arranging || Disposing || IsDisposed) return;
        _arranging = true;
        try
        {
            var bounds = DisplayRectangle;
            var range = default(ScrollRange);
            int width = 0;
            bool left = false;
            if (!SystemInformation.HighContrast && _content.IsHandleCreated && SupportsVerticalRail(_content))
            {
                var handle = _content.Handle;
                var info = new ScrollInfo { Size = Marshal.SizeOf<ScrollInfo>(), Mask = ScrollRangeAndPosition };
                var bar = new ScrollBarInfo { Size = Marshal.SizeOf<ScrollBarInfo>() };
                if ((GetWindowLong(handle, WindowStyleIndex) & HorizontalScrollStyle) == 0 && GetScrollInfo(handle, VerticalBar, ref info) &&
                    GetScrollBarInfo(handle, VerticalScrollObject, ref bar) && GetWindowRect(handle, out var window))
                {
                    range = new(info.Minimum, info.Maximum, info.Page, info.Position);
                    int barWidth = bar.Bounds.Right - bar.Bounds.Left;
                    if ((bar.State & InvisibleBar) == 0 && barWidth > 0 && barWidth < bounds.Width)
                    {
                        width = barWidth;
                        left = bar.Bounds.Left - window.Left < window.Right - bar.Bounds.Right;
                    }
                }
            }

            var view = new Rectangle(bounds.Left + (left ? width : 0), bounds.Top, Math.Max(0, bounds.Width - width), bounds.Height);
            _viewport.Bounds = view;
            // Keep the native window width and scroll range while clipping its bar.
            _content.Bounds = new(left ? -width : 0, 0, bounds.Width, bounds.Height);
            _rail.Bounds = new(left ? bounds.Left : view.Right, bounds.Top, width, bounds.Height);
            _rail.SetRange(range);
            _rail.Visible = width > 0;
        }
        finally { _arranging = false; }
    }

    private static bool SupportsVerticalRail(Control content) => content switch
    {
        ListBox { MultiColumn: false, HorizontalScrollbar: false, BorderStyle: BorderStyle.None } => true,
        TreeView { BorderStyle: BorderStyle.None } => true,
        ListView { View: View.Details, ShowGroups: false, BorderStyle: BorderStyle.None } => true,
        TextBox { Multiline: true, ScrollBars: ScrollBars.Vertical, BorderStyle: BorderStyle.None } => true,
        _ => false
    };

    private void ScrollTo(int position, int current)
    {
        if (position == current || !_content.IsHandleCreated) return;
        switch (_content)
        {
            case ListBox list when list.Items.Count > position:
                list.TopIndex = position;
                break;
            case TreeView { TopNode: { } first } tree:
                var node = first;
                int direction = Math.Sign(position - current);
                for (int index = current; index != position; index += direction)
                {
                    var next = direction > 0 ? node.NextVisibleNode : node.PrevVisibleNode;
                    if (next is null) break;
                    node = next;
                }
                tree.TopNode = node;
                break;
            case ListView list when list.Items.Count > position:
                list.TopItem = list.Items[position];
                break;
            case TextBox text:
                SendMessage(text.Handle, EditLineScrollMessage, 0, position - current);
                break;
        }
        RefreshViewport();
    }

    private readonly record struct ScrollRange(int Minimum, int Maximum, int Page, int Position)
    {
        internal int LastPosition => Math.Max(Minimum, Maximum - Math.Max(0, Page - 1));
        internal int Span => LastPosition - Minimum;
    }

    private void AttachObserver(object? sender, EventArgs e)
    {
        if (_observer.Handle == 0) _observer.AssignHandle(_content.Handle);
        ScheduleRefresh();
    }

    private void DetachObserver(object? sender, EventArgs e) => _observer.ReleaseHandle();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _content.HandleCreated -= AttachObserver;
            _content.HandleDestroyed -= DetachObserver;
            _observer.ReleaseHandle();
        }
        base.Dispose(disposing);
    }

    private sealed class ScrollObserver(RibbonThemedScrollHost owner) : NativeWindow
    {
        private const int PaintMessage = 0x000F, KeyDownMessage = 0x0100, VerticalScrollMessage = 0x0115, WheelMessage = 0x020A;
        private const int SetTopIndexMessage = 0x0197, SetCurrentSelectionMessage = 0x0186, SetSelectionMessage = 0x0185;

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            // Paint covers item and data-source mutations. Scroll messages also
            // keep the thumb current when the native list copies existing pixels.
            if (m.Msg is PaintMessage or KeyDownMessage or VerticalScrollMessage or WheelMessage or SetTopIndexMessage or SetCurrentSelectionMessage or SetSelectionMessage)
                owner.ScheduleRefresh();
        }
    }

    private sealed class ScrollRail : Control
    {
        private readonly RibbonThemedScrollHost _owner;
        private readonly RoundedPainter _thumbPainter = new();
        private ScrollRange _range;
        private bool _hot;
        private int? _dragOffset;
        private int _wheelDelta;

        internal ScrollRail(RibbonThemedScrollHost owner)
        {
            _owner = owner;
            TabStop = false;
            SetStyle(ControlStyles.Selectable, false);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        internal void SetRange(ScrollRange range)
        {
            if (_range == range) return;
            _range = range;
            Invalidate();
        }

        private Rectangle Track
        {
            get
            {
                int inset = RibbonLayoutEngine.Scale(3, DeviceDpi);
                return Rectangle.Inflate(ClientRectangle, -Math.Min(inset, Width / 3), -Math.Min(inset, Height / 3));
            }
        }

        private Rectangle Thumb
        {
            get
            {
                var track = Track;
                if (_range.Span == 0 || track.Height <= 0) return Rectangle.Empty;
                int minimum = Math.Min(track.Height, RibbonLayoutEngine.Scale(18, DeviceDpi));
                int height = Math.Clamp((int)Math.Round((double)track.Height * _range.Page / (_range.Maximum - _range.Minimum + 1)), minimum, track.Height);
                double progress = Math.Clamp((double)(_range.Position - _range.Minimum) / _range.Span, 0, 1);
                return new(track.X, track.Y + (int)Math.Round(progress * (track.Height - height)), track.Width, height);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(_owner._content.BackColor);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var thumb = Thumb;
            if (thumb.IsEmpty || !Enabled) return;
            var theme = _owner.Theme;
            var color = _dragOffset is not null || _hot ? theme.Accent
                : RibbonAccentStateSettings.Wash(_owner._content.ForeColor, _owner._content.BackColor, .48).Start;
            int radius = RibbonLayoutEngine.Scale(theme.CornerRadius, DeviceDpi);
            _thumbPainter.Draw(e.Graphics, thumb, radius, new(color), Color.Transparent, 0);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _thumbPainter.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            var thumb = Thumb;
            if (e.Button != MouseButtons.Left || thumb.IsEmpty) return;
            _owner._content.Focus();
            if (thumb.Contains(e.Location))
            {
                _dragOffset = e.Y - thumb.Top;
                Capture = true;
                Invalidate();
            }
            else ScrollBy(e.Y < thumb.Top ? -Math.Max(1, _range.Page) : Math.Max(1, _range.Page));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var thumb = Thumb;
            if (_dragOffset is { } offset && Track.Height > thumb.Height)
            {
                double ratio = Math.Clamp((double)(e.Y - Track.Top - offset) / (Track.Height - thumb.Height), 0, 1);
                _owner.ScrollTo(_range.Minimum + (int)Math.Round(ratio * _range.Span), _range.Position);
            }
            bool hot = thumb.Contains(e.Location);
            if (_hot == hot) return;
            _hot = hot;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && _dragOffset is not null) Capture = false;
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (_dragOffset is null) return;
            _dragOffset = null;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hot = false;
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _wheelDelta += e.Delta;
            int steps = _wheelDelta / 120;
            if (steps == 0) return;
            _wheelDelta %= 120;
            int lines = SystemInformation.MouseWheelScrollLines;
            ScrollBy(-steps * (lines < 0 ? Math.Max(1, _range.Page) : lines));
        }

        private void ScrollBy(int amount) => _owner.ScrollTo(Math.Clamp(_range.Position + amount, _range.Minimum, _range.LastPosition), _range.Position);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { internal int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct ScrollInfo { internal int Size, Mask, Minimum, Maximum, Page, Position, TrackPosition; }

    [StructLayout(LayoutKind.Sequential)]
    private struct ScrollBarInfo
    {
        internal int Size;
        internal NativeRect Bounds;
        internal int LineButton, ThumbTop, ThumbBottom, Reserved, State;
        private int _state1, _state2, _state3, _state4, _state5;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetScrollInfo(nint window, int bar, ref ScrollInfo info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetScrollBarInfo(nint window, int objectId, ref ScrollBarInfo info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(nint window, out NativeRect bounds);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nuint wParam, nint lParam);
}
