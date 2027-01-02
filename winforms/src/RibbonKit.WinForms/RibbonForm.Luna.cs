using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

public partial class RibbonForm
{
    private RibbonLunaWindowSettings? LunaWindow => _ribbon?.Theme.LunaWindow is { } window && SupportsCustomFrame ? window : null;
    private bool HasLunaFrame => FrameAppearance == RibbonWindowFrameAppearance.Luna && LunaWindow is not null;
    internal bool HasRestoredLunaRails => LunaInset > 0;
    internal bool CaptionActive => _captionActive;
    private int LunaInset => WindowState == FormWindowState.Normal && HasLunaFrame
        ? Math.Min(RibbonLayoutEngine.Scale(4, DeviceDpi), Math.Max(0, (Math.Min(ClientSize.Width, ClientSize.Height) - 1) / 2)) : 0;
    internal RibbonLunaCaptionMetrics? LunaCaption => LunaWindow is null ? null : new(DeviceDpi, _ribbon!.Density == RibbonDensity.Touch, LunaInset);
    internal bool HasBlueCaption => LunaWindow is not null && TitleBarColor.IsEmpty && _ribbon!.Theme.InactiveTitleBarBackgroundFill is not null;

    internal RibbonFrameOpening FrameOpening
    {
        get
        {
            var content = FrameContentBounds;
            if (LunaInset == 0) return new(content, 0, 0);
            return RibbonFrameOpening.Rounded(content, HasBlueCaption ? CaptionHeight : 0, DeviceDpi);
        }
    }

    internal bool UseBlueCaption(bool composited) => HasBlueCaption && (!composited || TitleBarTintOpacity == 1 || HasLunaFrame);

    internal void PaintBlueCaption(Graphics g, Rectangle canvas)
    {
        var ribbon = _ribbon!;
        LunaWindow!.PaintBand(ribbon.Painter, new(g, canvas, ribbon.Theme, ribbon.Font, DeviceDpi),
            CurrentCaptionFill(ribbon.Theme)!.Value, LunaInset, lip: true);
    }

    // Sample one gradient in the form's top rail and the ribbon's caption. The
    // temporary layer covers the ordinary lip and ends on the banner's first color.
    internal void PaintLunaBackstageCaption(Graphics graphics, Rectangle canvas, int topInset)
    {
        if (_ribbon is not { LunaBackstageAlpha: > 0 } ribbon) return;
        var palette = RibbonLunaBackstageSettings.For(ribbon.Theme);
        var fill = _captionActive ? palette.Caption : palette.InactiveCaption;
        byte alpha = ribbon.LunaBackstageAlpha;
        if (alpha < 255) fill = RibbonFillColors.Map(fill, color => Color.FromArgb(alpha, color));
        var mode = graphics.CompositingMode;
        try
        {
            graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;
            ribbon.Painter.PaintFill(new(graphics, canvas, ribbon.Theme, ribbon.Font, DeviceDpi)
                { BackgroundBounds = canvas with { Y = canvas.Top - topInset, Height = canvas.Height + topInset } }, fill);
        }
        finally { graphics.CompositingMode = mode; }
    }

    private void PaintLunaEdges(PaintEventArgs e, bool material)
    {
        var window = LunaWindow!;
        var ribbon = _ribbon!;
        var opening = FrameOpening;
        var bounds = opening.Bounds;
        var rail = _captionActive ? window.Active : window.Inactive;
        using var interior = opening.CreateRegion();
        using var ink = new SolidBrush(rail);
        int top = bounds.Top + opening.SquareHeader + opening.Radius;
        int bottom = bounds.Bottom - opening.Radius;
        Paint(new(0, 0, ClientSize.Width, top), ref _lunaTopBuffer);
        Paint(new(0, top, bounds.Left, bottom - top), ref _aeroSideBuffer);
        Paint(new(bounds.Right, top, ClientSize.Width - bounds.Right, bottom - top), ref _aeroSideBuffer);
        Paint(new(0, bottom, ClientSize.Width, ClientSize.Height - bottom), ref _aeroBottomBuffer);

        void Paint(Rectangle edge, ref RibbonBackdropBuffer? buffer)
        {
            if (edge.Width <= 0 || edge.Height <= 0 || !edge.IntersectsWith(e.ClipRectangle)) return;
            void Draw(Graphics g)
            {
                var state = g.Save();
                try
                {
                    g.ExcludeClip(interior);
                    g.FillRectangle(ink, edge);
                    if (edge.Top == 0)
                    {
                        var band = new Rectangle(0, 0, ClientSize.Width, CaptionHostBounds.Bottom);
                        if (opening.SquareHeader > 0)
                            window.PaintBand(ribbon.Painter, new(g, band, ribbon.Theme, ribbon.Font, DeviceDpi),
                                CurrentCaptionFill(ribbon.Theme)!.Value, 0, lip: false);
                        PaintLunaBackstageCaption(g, band, 0);
                    }
                }
                finally { g.Restore(state); }
            }
            if (material) (buffer ??= new()).Paint(e.Graphics, edge.Size, edge.Height, Color.Transparent, Draw, origin: edge.Location);
            else Draw(e.Graphics);
        }
    }
}
