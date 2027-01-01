using System.Drawing.Drawing2D;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

internal sealed class RibbonBackstage2007Renderer : RibbonBackstageRenderer
{
    internal override int GetBackstagePageBorderWidth(RibbonTheme theme, int dpi) => RibbonLayoutEngine.Scale(theme.BackstagePageBorderWidth ?? 0, dpi);
    internal override int GetBackstagePageCornerRadius(RibbonTheme theme, int dpi) => RibbonLayoutEngine.Scale(theme.BackstagePageCornerRadius ?? 0, dpi);
    internal override void DrawEntryState(RibbonRenderer owner, RibbonPaintContext context, bool selected)
    {
        if (!context.Hot && !context.Pressed && !selected) return;
        if (!context.Theme.BackstageFullWidthNavigation) { PaintNavigationState(owner, context, selected); return; }
        var fill = context.Pressed ? context.Theme.Pressed : selected ? context.Theme.BackstageSelectedFill : context.Theme.BackstageHoverFill;
        owner.PaintWorkspaceNavigation(context with { StateChecked = selected }, fill);
    }
    internal override void DrawBackground(RibbonRenderer owner, RibbonPaintContext context, int navigationWidth)
    {
        var theme = context.Theme;
        var settings = theme.BackstageAppearance?.Workspace;
        var metrics = RibbonPresentationResolver.Backstage(theme).ResolveMetrics(theme, context.Density);
        var geometry = RibbonBackstageWorkspaceGeometry.Measure(context.Bounds, context.DeviceDpi, metrics, context.BackstageWorkspaceHeaderHeight);
        owner.PaintFill(context, theme.BackstageNavigationFill);
        owner.PaintWorkspaceHeaderBackground(context with { Bounds = geometry.Header, BackgroundBounds = geometry.Header });
        if (geometry.Frame.Width <= 0 || geometry.Frame.Height <= 0) return;
        var border = WorkspaceBorderColor(theme);
        var saved = context.Graphics.Save();
        try
        {
            using var clip = RoundedPainter.CreateOpaqueRegion(geometry.Frame.Size, geometry.Radius);
            clip.Translate(geometry.Frame.Left, geometry.Frame.Top);
            context.Graphics.SetClip(clip, CombineMode.Intersect);
            owner.PaintFill(context with { Bounds = geometry.Frame, BackgroundBounds = geometry.Interior }, theme.BackstageNavigationFill);
            int pageLeft = Math.Clamp(context.Bounds.Left + navigationWidth, geometry.Interior.Left, geometry.Interior.Right);
            var page = Rectangle.FromLTRB(pageLeft, geometry.Interior.Top, geometry.Interior.Right, geometry.Interior.Bottom);
            owner.PaintFill(context with { Bounds = context.Directional(page), BackgroundBounds = context.Directional(page) }, new(theme.BackstagePageColor));
            if (geometry.Border > 0 && pageLeft > geometry.Interior.Left)
            {
                using var ink = new SolidBrush(border);
                context.Graphics.FillRectangle(ink, context.Directional(new(Math.Max(geometry.Interior.Left, pageLeft - geometry.Border), geometry.Interior.Top,
                    Math.Min(geometry.Border, pageLeft - geometry.Interior.Left), geometry.Interior.Height)));
            }
        }
        finally { context.Graphics.Restore(saved); }
        // Only the backing is clipped to fully covered pixels. The paired
        // perimeter needs its partial outer pixels to round into the gutter.
        owner.PaintWorkspaceRim(context, geometry, border, settings?.InnerBorderColor ?? Color.Empty);
    }
    internal static Color WorkspaceBorderColor(RibbonTheme theme) =>
        theme.BackstageAppearance?.Workspace is { BorderColor.IsEmpty: false } workspace ? workspace.BorderColor : theme.Border;

    internal static RibbonFill HeaderFill(RibbonTheme theme) => theme.BackstageAppearance?.Workspace?.HeaderBackground
        ?? theme.FileButtonAppearance?.Background ?? theme.IdentityAccent?.AdaptFill(theme.IdentityAccent.FileBackground, theme.Accent, theme.IdentityAccent.FileStrength) ?? new(theme.Accent);
}

public partial class RibbonRenderer
{
    internal void PaintWorkspaceRim(RibbonPaintContext context, RibbonBackstageWorkspaceGeometry geometry, Color border, Color highlight)
    {
        var mode = context.Graphics.CompositingMode;
        try
        {
            context.Graphics.CompositingMode = CompositingMode.SourceOver;
            _rounded.Draw(context.Graphics, geometry.Frame, geometry.Radius, new(Color.Transparent), border, geometry.Border,
                context.IsTopEdgeConnected, context.IsBottomEdgeConnected, highlight: highlight,
                highlightWidth: highlight.A > 0 ? geometry.InnerBorder : 0);
        }
        finally { context.Graphics.CompositingMode = mode; }
    }

    internal void PaintWorkspaceHeaderBackground(RibbonPaintContext c)
    {
        if (!c.BackstageHeaderBackgroundBounds.IsEmpty) c = c with { BackgroundBounds = c.BackstageHeaderBackgroundBounds };
        // Repeated native parent/child paints must not accumulate authored alpha.
        // This opaque presentation gives the header one stable navigation-color base.
        var mode = c.Graphics.CompositingMode;
        try
        {
            c.Graphics.CompositingMode = CompositingMode.SourceOver;
            PaintFill(c, new(Color.FromArgb(255, c.Theme.BackstageNavigationColor)));
            PaintFill(c, RibbonBackstage2007Renderer.HeaderFill(c.Theme));
        }
        finally { c.Graphics.CompositingMode = mode; }
    }
    internal void PaintWorkspaceNavigation(RibbonPaintContext c, RibbonFill fill)
    {
        var appearance = c.Theme.BackstageAppearance;
        var chrome = appearance?.Workspace?.NavigationStateChrome;
        var border = appearance is { NavigationBorderColor.IsEmpty: false } ? appearance.NavigationBorderColor : chrome?.Border(c, Color.Transparent) ?? Color.Transparent;
        int width = appearance?.NavigationBorderWidth is { } n ? RibbonLayoutEngine.Scale(n, c.DeviceDpi) : 1;
        RibbonStateChromeRenderer.Paint(_rounded, c, RibbonLayoutEngine.Scale(appearance?.NavigationCornerRadius ?? 3, c.DeviceDpi), fill, border, width, chrome);
    }

    /// <summary>Paints the Backstage header. Office 2007 includes document identity and the File visual. Luna leaves the banner clear for the native Back target. Bounds clips the paint and BackgroundBounds anchors the full header.</summary>
    public virtual void DrawBackstageHeader(RibbonPaintContext context, RibbonDropDownItem fileMenu, Rectangle applicationButtonBounds)
    {
        if (BackstageStyleRenderer(context.Theme) is RibbonBackstageLunaRenderer luna) { luna.DrawBanner(this, context); return; }
        var canvas = context.BackgroundBounds.IsEmpty ? context.Bounds : context.BackgroundBounds;
        PaintWorkspaceHeaderBackground(context with { BackgroundBounds = canvas });
        var saved = context.Graphics.Save();
        try
        {
            context.Graphics.SetClip(context.Bounds, CombineMode.Intersect);
            int S(int n) => RibbonLayoutEngine.Scale(n, context.DeviceDpi);
            var logicalOrb = context.RightToLeft ? RibbonDirection.Mirror(applicationButtonBounds, canvas) : applicationButtonBounds;
            Rectangle Place(Rectangle rect) => context.RightToLeft ? RibbonDirection.Mirror(rect, canvas) : rect;
            int left = Math.Min(canvas.Right, Math.Max(canvas.Left + S(12), logicalOrb.Right + S(8)));
            int right = Math.Min(canvas.Right, Math.Max(left, canvas.Left + S(context.Theme.BackstageAppearance?.Workspace?.ReturnWidth ?? 300)));
            bool showBack = RibbonPresentationResolver.Backstage(context.Theme).ResolveMetrics(context.Theme, context.Density).BackButtonVisible;
            if (showBack)
                DrawBackstageEntry(context with { Bounds = Place(Rectangle.FromLTRB(left, canvas.Top, right, canvas.Bottom)), BackgroundBounds = canvas }, null, false);
            if (applicationButtonBounds.Width > 0 && applicationButtonBounds.Height > 0)
            {
                var fileClip = context.Graphics.Save();
                try
                {
                    if (context.SuppressApplicationButton) context.Graphics.SetClip(Rectangle.Empty, CombineMode.Intersect);
                    DrawFileButton(context with { Bounds = applicationButtonBounds, Hot = false, Pressed = false, Focused = false, FileMenuPreviewOpen = true }, fileMenu);
                }
                finally { context.Graphics.Restore(fileClip); }
            }
            DrawWorkspaceDocument(context, canvas, showBack ? right + S(8) : left, fileMenu.Text);
        }
        finally { context.Graphics.Restore(saved); }
    }

    private void DrawWorkspaceDocument(RibbonPaintContext context, Rectangle canvas, int left, string fileText)
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, context.DeviceDpi);
        Rectangle Place(Rectangle rect) => context.RightToLeft ? RibbonDirection.Mirror(rect, canvas) : rect;
        int end = canvas.Right - S(16);
        int width = end - left;
        if (width <= 0 || canvas.Height <= 0) return;
        var ink = context.Theme.BackstageAppearance?.Workspace is { HeaderForeground.IsEmpty: false } a ? a.HeaderForeground : Color.White;
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping;
        string? status = context.BackstageDocumentStatus;
        int statusWidth = 0;
        if (!string.IsNullOrWhiteSpace(status))
        {
            int measured = TextRenderer.MeasureText(context.Graphics, status, context.Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
            int available = Math.Min(width / 3, width - S(72) - S(12));
            if (available >= Math.Min(measured, S(48))) statusWidth = Math.Min(measured, available);
        }
        // Center the text slightly below the gloss in the standalone band.
        int top = canvas.Top + Math.Min(S(8), canvas.Height / 4);
        if (statusWidth > 0)
        {
            DrawText(context with { Bounds = Place(Rectangle.FromLTRB(end - statusWidth, top, end, canvas.Bottom)) }, status!, ink, flags | TextFormatFlags.Right);
            end -= statusWidth + S(12);
        }
        string? name = context.BackstageDocumentName;
        var bounds = Place(Rectangle.FromLTRB(left, top, end, canvas.Bottom));
        if (string.IsNullOrWhiteSpace(name))
            DrawText(context with { Bounds = bounds }, fileText, ink, flags);
        else
        {
            using var nameFont = new Font(context.Font, context.Font.Style | FontStyle.Bold);
            DrawText(context with { Bounds = bounds, Font = nameFont }, name, ink, flags);
        }
    }

    private void DrawWorkspaceReturn(RibbonPaintContext c)
    {
        int S(int n) => RibbonLayoutEngine.Scale(n, c.DeviceDpi);
        PaintWorkspaceHeaderBackground(c);
        var settings = c.Theme.BackstageAppearance?.Workspace;
        var ink = settings is { HeaderForeground.IsEmpty: false } ? settings.HeaderForeground : Color.White;
        var target = Rectangle.Inflate(c.Bounds, -Math.Min(S(4), c.Bounds.Width / 2), -Math.Min(S(4), c.Bounds.Height / 2));
        if (c.Hot || c.Pressed)
        {
            PaintRounded(c with { Bounds = target }, S(3), c.Pressed ? c.Theme.Pressed : c.Theme.Hover,
                settings?.NavigationStateChrome?.Border(c, c.Theme.Border) ?? c.Theme.Border, 1);
            ink = c.Theme.BackstageNavigationInk;
        }
        if (target.Width > S(24) && target.Height > 0)
        {
            int x = target.Left + S(12), y = target.Top + target.Height / 2;
            using var pen = new Pen(ink, Math.Max(1, S(2))) { LineJoin = LineJoin.Round };
            int Place(int value) => c.RightToLeft ? target.Left + target.Right - 1 - value : value;
            c.Graphics.DrawLines(pen, new Point[] { new(Place(x + S(5)), y - S(5)), new(Place(x), y), new(Place(x + S(5)), y + S(5)) });
            c.Graphics.DrawLine(pen, Place(x), y, Place(x + S(13)), y);
            DrawText(c with { Bounds = c.Directional(Rectangle.FromLTRB(x + S(24), target.Top, target.Right, target.Bottom)) }, settings?.ReturnText ?? RibbonLocalization.GetString("BackToDocument"), ink,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }
        if (c.Focused) DrawFocus(c with { Bounds = target });
    }
}
