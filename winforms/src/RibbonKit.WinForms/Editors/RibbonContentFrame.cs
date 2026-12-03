using System.Runtime.InteropServices;

namespace RibbonKit.WinForms;

/// <summary>Paints an opt-in themed editor outline around an inset native control.</summary>
public sealed class RibbonContentFrame : Panel, IRibbonAppearanceAware
{
    private readonly RibbonRenderer _renderer = new();
    private RibbonTheme _theme = RibbonThemes.Office2024Light;
    private bool _hot;

    /// <summary>Creates a frame with clearance for the default editor corners.</summary>
    public RibbonContentFrame()
    {
        Padding = new(3);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    /// <inheritdoc />
    public void OnRibbonAppearanceChanged(RibbonContentAppearance appearance) => RibbonContentTheming.Apply(this, appearance);

    internal void SetAppearance(RibbonContentAppearance appearance)
    {
        _theme = appearance.Theme;
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        var child = Controls.Count == 1 ? Controls[0] : null;
        var native = child is RibbonThemedScrollHost host ? host.Content : child;
        var fill = native?.BackColor ?? _theme.EditorColor;
        bool highContrast = SystemInformation.HighContrast;
        var radius = highContrast ? 0 : _theme.EditorAppearance?.CornerRadius;
        var border = highContrast ? SystemColors.WindowText : _theme.EditorBorderColor;
        if (!highContrast && child is { Enabled: true } && IsEditor(child))
            border = RibbonContentTheming.FieldBorder(_theme, child.ForeColor, ContainsFocus, _hot);
        else if (!highContrast && ContainsFocus && _theme.EditorAppearance is { ActiveBorderColor.IsEmpty: false } editor)
            border = editor.ActiveBorderColor;
        RibbonContentTheming.DrawFrame(_renderer, new(e.Graphics, ClientRectangle, _theme, Font, DeviceDpi), new(fill), border, radius);
        base.OnPaint(e);
    }

    /// <inheritdoc />
    protected override void OnEnter(EventArgs e) { base.OnEnter(e); InvalidateBorder(); }

    /// <inheritdoc />
    protected override void OnLeave(EventArgs e) { base.OnLeave(e); InvalidateBorder(); }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (ClientRectangle.Contains(e.Location)) SetHot(true);
        else UpdateHover();
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); UpdateHover(); }

    /// <inheritdoc />
    protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); UpdateHover(); }

    /// <inheritdoc />
    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is { } child && IsEditor(child)) TrackEditor(child, attach: true);
        UpdateHover();
    }

    /// <inheritdoc />
    protected override void OnControlRemoved(ControlEventArgs e)
    {
        if (e.Control is { } child && IsEditor(child)) TrackEditor(child, attach: false);
        base.OnControlRemoved(e);
        UpdateHover();
    }

    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        _hot = false;
        base.OnHandleDestroyed(e);
    }

    private static bool IsEditor(Control child) => child is TextBoxBase or ComboBox or NumericUpDown;

    private void TrackEditor(Control editor, bool attach)
    {
        Track(editor);
        if (editor is NumericUpDown)
            foreach (Control child in editor.Controls) Track(child);

        void Track(Control control)
        {
            if (attach)
            {
                control.MouseMove += EditorMouseMove;
                control.MouseLeave += EditorPointerChanged;
                control.EnabledChanged += EditorPointerChanged;
                control.VisibleChanged += EditorPointerChanged;
            }
            else
            {
                control.MouseMove -= EditorMouseMove;
                control.MouseLeave -= EditorPointerChanged;
                control.EnabledChanged -= EditorPointerChanged;
                control.VisibleChanged -= EditorPointerChanged;
            }
        }
    }

    private void EditorPointerChanged(object? sender, EventArgs e) => UpdateHover();

    private void EditorMouseMove(object? sender, MouseEventArgs e)
    {
        if (sender is Control editor && editor.ClientRectangle.Contains(e.Location)) SetHot(true);
        else UpdateHover();
    }

    private bool CanHover => IsHandleCreated && Visible && !SystemInformation.HighContrast &&
        Controls.Count == 1 && Controls[0] is { Enabled: true, Visible: true } editor && IsEditor(editor);

    private void UpdateHover()
    {
        bool hot = false;
        if (CanHover)
        {
            // Moving between the frame, the EDIT and the spin buttons must keep one outline.
            var pointerWindow = WindowFromPoint(MousePosition);
            hot = pointerWindow == Handle || IsChild(Handle, pointerWindow);
        }
        SetHot(hot);
    }

    private void SetHot(bool hot)
    {
        hot = hot && CanHover;
        if (hot == _hot) return;
        _hot = hot;
        InvalidateBorder();
    }

    private void InvalidateBorder()
    {
        if (!IsHandleCreated || SystemInformation.HighContrast) return;
        using var border = new Region(ClientRectangle);
        foreach (Control child in Controls) border.Exclude(child.Bounds);
        Invalidate(border);
    }

    [DllImport("user32.dll")] private static extern nint WindowFromPoint(Point point);
    [DllImport("user32.dll")] private static extern bool IsChild(nint parent, nint child);

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing) _renderer.Dispose();
        base.Dispose(disposing);
    }
}
