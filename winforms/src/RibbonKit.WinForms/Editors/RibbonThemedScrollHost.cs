using System.ComponentModel;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

/// <summary>Controls whether a themed vertical scrollbar includes line-scroll arrows.</summary>
public enum RibbonScrollButtonVisibility
{
    /// <summary>Shows arrows in the Office 2007, Office 2010 and Luna Blue palettes.</summary>
    ThemeDefault,
    /// <summary>Shows arrows whenever the themed scrollbar has room for them.</summary>
    Visible,
    /// <summary>Hides arrows on the themed scrollbar.</summary>
    Hidden
}

/// <summary>Hosts a native list, tree or multiline editor with a palette-painted vertical scrollbar.</summary>
public sealed class RibbonThemedScrollHost : UserControl, IRibbonAppearanceAware
{
    private const int VerticalBar = 1, VerticalScrollObject = -5, WindowStyleIndex = -16;
    private const int ScrollRangeAndPosition = 7, InvisibleBar = 0x8000;
    private const int HorizontalScrollStyle = 0x00100000, EditLineScrollMessage = 0x00B6, VerticalScrollMessage = 0x0115;
    private readonly Panel _viewport = new();
    private readonly Control _content;
    private readonly ScrollObserver _observer;
    private readonly ScrollRail _rail;
    private RibbonTheme _theme = RibbonThemes.Office2024Light;
    private RibbonScrollButtonVisibility _scrollButtonVisibility;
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
        content.EnabledChanged += OnContentEnabledChanged;
        _viewport.Controls.Add(content);
        Controls.AddRange([_viewport, _rail]);
        RibbonContentEditorOpacity.Attach(content);
        if (content.IsHandleCreated) AttachObserver(content, EventArgs.Empty);
        ApplyColors();
    }

    /// <summary>Gets the owned native control for editing, binding and selection. Use the wrapper for layout.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control Content => _content;

    /// <summary>Gets or sets the arrow visibility for the themed vertical scrollbar on this host.</summary>
    [Category("Appearance"), DefaultValue(RibbonScrollButtonVisibility.ThemeDefault)]
    public RibbonScrollButtonVisibility ScrollButtonVisibility
    {
        get => _scrollButtonVisibility;
        set
        {
            if (!Enum.IsDefined(value))
                throw new InvalidEnumArgumentException(nameof(value), (int)value, typeof(RibbonScrollButtonVisibility));
            if (_scrollButtonVisibility == value) return;
            bool showedButtons = ShowScrollButtons;
            _scrollButtonVisibility = value;
            if (showedButtons != ShowScrollButtons) _rail.ResetInteraction();
        }
    }

    private bool ShowScrollButtons => _scrollButtonVisibility == RibbonScrollButtonVisibility.Visible ||
        _scrollButtonVisibility == RibbonScrollButtonVisibility.ThemeDefault && _theme.ShowHostedScrollButtonsByDefault;

    /// <summary>Gets or sets the palette for the list and its scrollbar. Standard system chrome remains available in high contrast.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonTheme Theme
    {
        get => _theme;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(_theme, value)) return;
            bool showedButtons = ShowScrollButtons;
            int? previousWidth = _theme.EditorBevel?.RailWidth;
            _theme = value;
            if (showedButtons != ShowScrollButtons || previousWidth != value.EditorBevel?.RailWidth) _rail.ResetInteraction();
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

    /// <inheritdoc />
    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        if (_content is not null) RibbonContentEditorOpacity.Refresh(_content);
    }

    private void RefreshViewport()
    {
        if (_arranging || Disposing || IsDisposed) return;
        _arranging = true;
        try
        {
            var bounds = DisplayRectangle;
            var range = default(ScrollRange);
            int width = 0, nativeWidth = 0;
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
                        nativeWidth = barWidth;
                        width = _theme.EditorBevel is { } bevel
                            ? Math.Min(bounds.Width - 1, RibbonLayoutEngine.Scale(bevel.RailWidth, DeviceDpi)) : nativeWidth;
                        left = bar.Bounds.Left - window.Left < window.Right - bar.Bounds.Right;
                    }
                }
            }

            var view = new Rectangle(bounds.Left + (left ? width : 0), bounds.Top, Math.Max(0, bounds.Width - width), bounds.Height);
            _viewport.Bounds = view;
            // Only clip the OS bar. The themed rail may have a different thickness.
            _content.Bounds = new(left ? -nativeWidth : 0, 0, view.Width + nativeWidth, bounds.Height);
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

    private void ScrollLine(bool up)
    {
        const nuint lineUp = 0, lineDown = 1;
        if (!_content.IsHandleCreated) return;
        SendMessage(_content.Handle, VerticalScrollMessage, up ? lineUp : lineDown, 0);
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

    private void DetachObserver(object? sender, EventArgs e)
    {
        _observer.ReleaseHandle();
        _rail.ResetInteraction();
    }

    private void OnContentEnabledChanged(object? sender, EventArgs e) => _rail.ResetInteraction();

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _content.HandleCreated -= AttachObserver;
            _content.HandleDestroyed -= DetachObserver;
            _content.EnabledChanged -= OnContentEnabledChanged;
            _observer.ReleaseHandle();
        }
        base.Dispose(disposing);
    }

    private sealed class ScrollObserver(RibbonThemedScrollHost owner) : NativeWindow
    {
        private const int PaintMessage = 0x000F, KeyDownMessage = 0x0100, WheelMessage = 0x020A;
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
        private enum ScrollArrow { None, Up, Down }

        private readonly record struct RailLayout(Rectangle Track, Rectangle Up, Rectangle Down, Rectangle Bounds)
        {
            internal ScrollArrow HitArrow(Point point) => Up.Contains(point) ? ScrollArrow.Up :
                Down.Contains(point) ? ScrollArrow.Down : ScrollArrow.None;
        }

        private readonly RibbonThemedScrollHost _owner;
        private readonly RibbonRenderer _renderer = new();
        private ScrollRange _range;
        private bool _hotThumb;
        private ScrollArrow _hotArrow, _pressedArrow;
        private int? _dragOffset;
        private int _wheelDelta;
        private System.Windows.Forms.Timer? _repeatTimer;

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

        internal void ResetInteraction()
        {
            _hotThumb = false;
            _hotArrow = ScrollArrow.None;
            _wheelDelta = 0;
            EndGesture();
        }

        private RailLayout MeasureRail()
        {
            if (_owner.Theme.EditorBevel is not null)
            {
                int edge = Math.Min(RibbonLayoutEngine.Scale(1, DeviceDpi), Math.Min(Width, Height) / 2);
                var inner = Rectangle.Inflate(ClientRectangle, -edge, -edge);
                int side = inner.Width;
                if (!_owner.ShowScrollButtons || side <= 0 || inner.Height < side * 2 + RibbonLayoutEngine.Scale(18, DeviceDpi))
                    return new(inner, Rectangle.Empty, Rectangle.Empty, inner);
                return new(Rectangle.Inflate(inner, 0, -side), inner with { Height = side },
                    inner with { Y = inner.Bottom - side, Height = side }, inner);
            }
            int inset = RibbonLayoutEngine.Scale(3, DeviceDpi);
            var track = Rectangle.Inflate(ClientRectangle, -Math.Min(inset, Width / 3), -Math.Min(inset, Height / 3));
            int buttonHeight = Math.Min(Width, RibbonLayoutEngine.Scale(16, DeviceDpi));
            if (!_owner.ShowScrollButtons || buttonHeight == 0 || track.Height < 2 * buttonHeight + RibbonLayoutEngine.Scale(18, DeviceDpi))
                return new(track, Rectangle.Empty, Rectangle.Empty, ClientRectangle);
            var up = new Rectangle(0, 0, Width, buttonHeight);
            var down = new Rectangle(0, Height - buttonHeight, Width, buttonHeight);
            return new(Rectangle.Inflate(track, 0, -buttonHeight), up, down, ClientRectangle);
        }

        private Rectangle MeasureThumb(Rectangle track)
        {
            if (_range.Span == 0 || track.Height <= 0) return Rectangle.Empty;
            int minimum = Math.Min(track.Height, RibbonLayoutEngine.Scale(18, DeviceDpi));
            int height = Math.Clamp((int)Math.Round((double)track.Height * _range.Page / (_range.Maximum - _range.Minimum + 1)), minimum, track.Height);
            double progress = Math.Clamp((double)(_range.Position - _range.Minimum) / _range.Span, 0, 1);
            return new(track.X, track.Y + (int)Math.Round(progress * (track.Height - height)), track.Width, height);
        }

        protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(_owner._content.BackColor);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var layout = MeasureRail();
            var theme = _owner.Theme;
            var context = new RibbonPaintContext(e.Graphics, ClientRectangle, theme, Font, DeviceDpi);
            if (theme.EditorBevel is { } bevel)
                _renderer.PaintRounded(context, 0, new(Color.White), bevel.TrackBorder, RibbonLayoutEngine.Scale(1, DeviceDpi));
            if (!layout.Up.IsEmpty)
            {
                PaintArrow(context with { Bounds = layout.Up }, ScrollArrow.Up);
                PaintArrow(context with { Bounds = layout.Down }, ScrollArrow.Down);
            }
            var thumb = MeasureThumb(layout.Track);
            if (thumb.IsEmpty) return;
            if (theme.EditorBevel is { } editor)
            {
                editor.DrawButton(_renderer, context with { Bounds = thumb, Hot = _hotThumb, Pressed = _dragOffset is not null },
                    Enabled && _owner._content.Enabled, thumb: true);
                return;
            }
            if (!Enabled) return;
            var color = _dragOffset is not null || _hotThumb ? theme.Accent
                : RibbonAccentStateSettings.Wash(_owner._content.ForeColor, _owner._content.BackColor, .48).Start;
            int radius = RibbonLayoutEngine.Scale(theme.CornerRadius, DeviceDpi);
            _renderer.PaintRounded(context with { Bounds = thumb }, radius, new(color), Color.Transparent, 0);
        }

        private void PaintArrow(RibbonPaintContext context, ScrollArrow arrow)
        {
            bool enabled = CanScrollLine(arrow);
            bool hot = enabled && _hotArrow == arrow;
            var ink = RibbonContentTheming.PaintEditorButton(_renderer,
                context with { Hot = hot, Pressed = hot && _pressedArrow == arrow },
                _owner._content.BackColor, _owner._content.ForeColor, enabled);
            if (!enabled)
                ink = RibbonAccentStateSettings.Wash(_owner._content.ForeColor, _owner._content.BackColor, .42).Start;
            RibbonArrowPainter.DrawVertical(context.Graphics, context.Bounds, context.DeviceDpi, ink,
                arrow == ScrollArrow.Up, context.Theme.Chevrons);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _repeatTimer?.Dispose();
                _repeatTimer = null;
                _renderer.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !_owner._content.Enabled) return;
            var layout = MeasureRail();
            var arrow = layout.HitArrow(e.Location);
            if (arrow != ScrollArrow.None)
            {
                if (CanScrollLine(arrow)) BeginArrowGesture(arrow);
                return;
            }
            if (!layout.Bounds.Contains(e.Location)) return;
            var thumb = MeasureThumb(layout.Track);
            if (thumb.IsEmpty) return;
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
            var layout = MeasureRail();
            var thumb = MeasureThumb(layout.Track);
            if (_dragOffset is { } offset && layout.Track.Height > thumb.Height)
            {
                double ratio = Math.Clamp((double)(e.Y - layout.Track.Top - offset) / (layout.Track.Height - thumb.Height), 0, 1);
                _owner.ScrollTo(_range.Minimum + (int)Math.Round(ratio * _range.Span), _range.Position);
            }
            bool hotThumb = thumb.Contains(e.Location);
            var hotArrow = layout.HitArrow(e.Location);
            if (_hotThumb == hotThumb && _hotArrow == hotArrow) return;
            _hotThumb = hotThumb;
            _hotArrow = hotArrow;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && (_dragOffset is not null || _pressedArrow != ScrollArrow.None)) EndGesture();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && (_dragOffset is not null || _pressedArrow != ScrollArrow.None)) EndGesture();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hotThumb = false;
            _hotArrow = ScrollArrow.None;
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) ResetInteraction();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!_owner._content.Enabled) return;
            _wheelDelta += e.Delta;
            int steps = _wheelDelta / 120;
            if (steps == 0) return;
            _wheelDelta %= 120;
            int lines = SystemInformation.MouseWheelScrollLines;
            ScrollBy(-steps * (lines < 0 ? Math.Max(1, _range.Page) : lines));
        }

        private void ScrollBy(int amount) => _owner.ScrollTo(Math.Clamp(_range.Position + amount, _range.Minimum, _range.LastPosition), _range.Position);

        private bool CanScrollLine(ScrollArrow arrow) => Enabled && _owner._content.Enabled && (arrow switch
        {
            ScrollArrow.Up => _range.Position > _range.Minimum,
            ScrollArrow.Down => _range.Position < _range.LastPosition,
            _ => false
        });

        private void BeginArrowGesture(ScrollArrow arrow)
        {
            _owner._content.Focus();
            _hotArrow = _pressedArrow = arrow;
            Capture = true;
            _owner.ScrollLine(arrow == ScrollArrow.Up);
            if (Capture && CanScrollLine(arrow))
            {
                if (_repeatTimer is null)
                {
                    _repeatTimer = new();
                    _repeatTimer.Tick += RepeatArrow;
                }
                _repeatTimer.Interval = 350;
                _repeatTimer.Start();
            }
            Invalidate();
        }

        private void RepeatArrow(object? sender, EventArgs e)
        {
            if (!Capture || !CanScrollLine(_pressedArrow) || MeasureRail().Up.IsEmpty)
            {
                _repeatTimer?.Stop();
                return;
            }
            _repeatTimer!.Interval = 90;
            if (_hotArrow == _pressedArrow) _owner.ScrollLine(_pressedArrow == ScrollArrow.Up);
        }

        private void EndGesture()
        {
            _repeatTimer?.Stop();
            _pressedArrow = ScrollArrow.None;
            _dragOffset = null;
            if (Capture) Capture = false;
            Invalidate();
        }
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
