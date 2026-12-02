namespace RibbonKit.WinForms;

/// <summary>Paints an opt-in themed editor outline around an inset native control.</summary>
public sealed class RibbonContentFrame : Panel, IRibbonAppearanceAware
{
    private readonly RibbonRenderer _renderer = new();
    private RibbonTheme _theme = RibbonThemes.Office2024Light;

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
        if (!highContrast && ContainsFocus && _theme.EditorAppearance is { ActiveBorderColor.IsEmpty: false } editor)
            border = editor.ActiveBorderColor;
        RibbonContentTheming.DrawFrame(_renderer, new(e.Graphics, ClientRectangle, _theme, Font, DeviceDpi), new(fill), border, radius);
        base.OnPaint(e);
    }

    /// <inheritdoc />
    protected override void OnEnter(EventArgs e) { base.OnEnter(e); InvalidateFocusBorder(); }

    /// <inheritdoc />
    protected override void OnLeave(EventArgs e) { base.OnLeave(e); InvalidateFocusBorder(); }

    private void InvalidateFocusBorder()
    {
        if (SystemInformation.HighContrast || _theme.EditorAppearance is not { ActiveBorderColor.IsEmpty: false }) return;
        using var border = new Region(ClientRectangle);
        foreach (Control child in Controls) border.Exclude(child.Bounds);
        Invalidate(border);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing) _renderer.Dispose();
        base.Dispose(disposing);
    }
}
