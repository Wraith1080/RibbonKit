using RibbonKit.WinForms.Layout;

using System.Drawing.Drawing2D;

namespace RibbonKit.WinForms;

public partial class RibbonRenderer
{
    /// <summary>Gets the body, joined QAT/message and standalone panel corner radius in device pixels. The neutral renderer returns zero. Office resolves BodyCornerRadius, or its legacy doubled CornerRadius at null. Measurement must not mutate ribbon state.</summary>
    public virtual int GetBodyCornerRadius(RibbonTheme theme, int deviceDpi) => 0;
    /// <summary>Gets required body-shadow clearance in device pixels. Neutral returns empty. Explicit body shadow overrides reserve at least this space without mutating authored BodyMargin; layout clamps each side to 128 logical pixels. Null shadow roles preserve legacy margins. Measurement must not mutate ribbon state.</summary>
    public virtual Padding GetBodyShadowPadding(RibbonTheme theme, int deviceDpi) => Padding.Empty;
    internal bool PaintRibbonEdgeShadow(RibbonPaintContext context, int bottom)
    {
        if (context.Theme.BodyAppearance?.ShadowBelowRibbonOnly != true) return false;
        int depth = GetBodyShadowPadding(context.Theme, context.DeviceDpi).Bottom;
        var bounds = context.Bounds;
        if (depth <= 0 || bounds.Width <= 0 || bottom <= bounds.Top) return true;
        var state = context.Graphics.Save();
        try
        {
            context.Graphics.SetClip(new Rectangle(bounds.Left, bottom, bounds.Width, depth), CombineMode.Intersect);
            PaintShadow(context with { Bounds = Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bottom), IsBottomEdgeConnected = false }, 0);
        }
        finally { context.Graphics.Restore(state); }
        return true;
    }
    /// <summary>Gets floating popup shadow/frame clearance on each side in device pixels. Null blur/offset roles retain eight logical pixels with legacy DPI rounding; authored offsets reserve scaled blur plus the larger absolute offset, with at least one device pixel. Native chrome, tip placement and popup motion share it, clamped to 128 logical pixels. Custom painters should reserve their complete footprint without mutating ribbon state.</summary>
    public virtual int GetPopupShadowPadding(RibbonTheme theme, int deviceDpi) =>
        new RibbonPopupFrameMetrics(theme, deviceDpi, RibbonPresentationResolver.PopupFrame).ShadowPadding;
}
