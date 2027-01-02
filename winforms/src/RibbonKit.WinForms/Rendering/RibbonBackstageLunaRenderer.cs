using System.Drawing.Drawing2D;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

internal sealed record RibbonLunaBackstageSettings(RibbonFill Caption, RibbonFill InactiveCaption,
    RibbonFill Banner, RibbonFill InactiveBanner, RibbonFill Edge, RibbonFill InactiveEdge)
{
    internal static RibbonLunaBackstageSettings For(RibbonTheme theme) =>
        theme.LunaBackstage ?? RibbonThemes.WindowsXpLunaBlue.LunaBackstage!;
}

internal sealed class RibbonBackstageLunaRenderer : RibbonBackstageRenderer
{
    internal override int GetBackstagePageBorderWidth(RibbonTheme theme, int dpi) => RibbonLayoutEngine.Scale(theme.BackstagePageBorderWidth ?? 0, dpi);
    internal override int GetBackstagePageCornerRadius(RibbonTheme theme, int dpi) => RibbonLayoutEngine.Scale(theme.BackstagePageCornerRadius ?? 0, dpi);

    internal override void DrawBackground(RibbonRenderer owner, RibbonPaintContext c, int navigationWidth)
    {
        var bounds = c.Bounds;
        int bottom = Math.Max(bounds.Top + c.BackstageWorkspaceHeaderHeight,
            bounds.Bottom - RibbonBackstageLunaLayout.BaseHeight(c.DeviceDpi, c.BackstageHasBottomRail));
        var panes = Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bottom);
        owner.DrawRoundedBackstageBackground(c with { Bounds = panes }, navigationWidth);
        if (navigationWidth > 0 && navigationWidth < panes.Width)
        {
            var divider = new Rectangle(panes.Left + navigationWidth, panes.Top, 1, panes.Height);
            var color = c.Theme.BackstageAppearance is { PageBorderColor.IsEmpty: false } a ? a.PageBorderColor : c.Theme.Border;
            owner.PaintFill(c with { Bounds = c.Directional(divider) }, new(color));
        }
        if (bottom >= bounds.Bottom) return;
        var band = Rectangle.FromLTRB(bounds.Left, bottom, bounds.Right, bounds.Bottom);
        var fill = c.Theme.ApplicationMenuAppearance?.FooterSurfaceBackground ?? RibbonThemes.WindowsXpLunaBlue.ApplicationMenuAppearance!.FooterSurfaceBackground!.Value;
        owner.PaintFill(c with { Bounds = band, BackgroundBounds = band }, fill);
    }

    internal override void DrawEntryState(RibbonRenderer owner, RibbonPaintContext c, bool selected)
    {
        if (selected || c.Hot || c.Pressed) PaintNavigationState(owner, c, selected);
    }

    internal void DrawBanner(RibbonRenderer owner, RibbonPaintContext c)
    {
        var canvas = c.BackgroundBounds.IsEmpty ? c.Bounds : c.BackgroundBounds;
        var palette = RibbonLunaBackstageSettings.For(c.Theme);
        var menu = c.Theme.LunaMenu ?? RibbonThemes.WindowsXpLunaBlue.LunaMenu!;
        var state = c.Graphics.Save();
        try
        {
            c.Graphics.SetClip(c.Bounds, CombineMode.Intersect);
            // The banner and its Back child share the frame color at both ends.
            menu.DrawBanner(owner, c, canvas, c.BackstageInactive ? palette.InactiveBanner : palette.Banner,
                c.BackstageInactive ? palette.InactiveEdge : palette.Edge);
        }
        finally { c.Graphics.Restore(state); }
    }

    internal void DrawBack(RibbonRenderer owner, RibbonPaintContext c)
    {
        DrawBanner(owner, c);
        var metrics = RibbonPresentationResolver.Backstage(c.Theme).ResolveMetrics(c.Theme, c.Density);
        int S(int n) => RibbonLayoutEngine.Scale(n, c.DeviceDpi);
        var slot = c.Bounds;
        int side = Math.Min(Math.Min(slot.Width, slot.Height), S(metrics.BackSize));
        if (side <= 0) return;
        var face = new Rectangle(slot.Left + (slot.Width - side) / 2, slot.Top + (slot.Height - side) / 2, side, side);
        var file = c.Theme.LunaBackstage is not null ? c.Theme.FileButtonAppearance : null;
        var fallback = RibbonThemes.WindowsXpLunaBlue.FileButtonAppearance!;
        var fill = c.Pressed ? file?.PressedBackground ?? fallback.PressedBackground :
            c.Hot ? file?.HoverBackground ?? fallback.HoverBackground : file?.Background ?? fallback.Background;
        owner.PaintFilledHeaderState(c with { Bounds = face, StatePressed = c.Pressed },
            S(c.Theme.BackstageBackButtonCornerRadius ?? 4), fill!.Value, file?.StateChrome ?? fallback.StateChrome, Color.White);
        float scale = Math.Min(side / 26f, (float)(c.Theme.BackstageAppearance?.BackGlyphScale ?? 1) * c.DeviceDpi / 96f);
        var state = c.Graphics.Save();
        try
        {
            c.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            c.Graphics.TranslateTransform(face.Left + (side - 1) / 2f, face.Top + (side - 1) / 2f);
            if (scale > 0)
            {
                c.Graphics.ScaleTransform(c.RightToLeft ? -scale : scale, scale);
                c.Graphics.FillPolygon(Brushes.White, new PointF[] { new(-10, 0), new(-1, -9), new(2, -6), new(-2, -2),
                    new(10, -2), new(10, 2), new(-2, 2), new(2, 6), new(-1, 9) });
            }
        }
        finally { c.Graphics.Restore(state); }
        if (c.Focused) owner.DrawFocus(c with { Bounds = Rectangle.Inflate(slot, -1, -1), FocusInk = Color.White });
    }
}
