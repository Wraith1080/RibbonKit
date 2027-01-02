namespace RibbonKit.WinForms;

/// <summary>Office 2024 inspired rounded chrome over the shared ribbon rendering foundation.</summary>
public class RibbonOffice2024Renderer : RibbonRenderer
{
    /// <summary>Initializes the default Office 2024 inspired renderer.</summary>
    public RibbonOffice2024Renderer() { }
    /// <inheritdoc />
    public override int GetBodyCornerRadius(RibbonTheme theme, int deviceDpi) => new Layout.RibbonBodyFrameMetrics(theme, deviceDpi, RibbonPresentationResolver.OfficeBody).Radius;
    /// <inheritdoc />
    public override Padding GetBodyShadowPadding(RibbonTheme theme, int deviceDpi) => new Layout.RibbonBodyFrameMetrics(theme, deviceDpi, RibbonPresentationResolver.OfficeBody).ShadowPadding;
    /// <inheritdoc />
    public override int GetBackstagePageShadowInset(RibbonTheme theme, int deviceDpi) => BackstageStyleRenderer(theme).GetBackstagePageShadowInset(theme, deviceDpi);
    /// <inheritdoc />
    public override int GetBackstagePageBorderWidth(RibbonTheme theme, int deviceDpi) => BackstageStyleRenderer(theme).GetBackstagePageBorderWidth(theme, deviceDpi);
    /// <inheritdoc />
    public override int GetBackstagePageCornerRadius(RibbonTheme theme, int deviceDpi) => BackstageStyleRenderer(theme).GetBackstagePageCornerRadius(theme, deviceDpi);
    /// <inheritdoc />
    public override void DrawBackstageBackground(RibbonPaintContext context, int navigationWidth)
        => PaintBackstageFrame(context, navigationWidth, content => BackstageStyleRenderer(context.Theme).DrawBackground(this, content, navigationWidth));
    /// <inheritdoc />
    public override bool JoinBelowRibbonQuickAccess => true;
    /// <inheritdoc />
    public override bool JoinMessageBarToBody => true;
    internal override bool PaintConnectedMessageShadow(RibbonPaintContext context, Rectangle upper, Rectangle messages)
        => RibbonBodyRenderer.PaintConnectedMessageShadow(this, context, upper, messages);
    /// <inheritdoc />
    public override void DrawMessageBar(RibbonPaintContext context) => RibbonBodyRenderer.DrawMessageBar(this, context);
    /// <inheritdoc />
    public override void DrawQuickAccessToolbar(RibbonPaintContext context, RibbonQuickAccessPosition position)
    {
        if (position != RibbonQuickAccessPosition.BelowRibbon || !JoinBelowRibbonQuickAccess)
        {
            base.DrawQuickAccessToolbar(context, position);
            return;
        }
        RibbonBodyRenderer.DrawJoinedQuickAccess(this, context);
    }
    /// <inheritdoc />
    public override void DrawGalleryHeading(RibbonPaintContext context, string text)
    {
        if (context.IsMenuHeading) { RibbonMenuDecorationRenderer.DrawHeading(this, context, text, galleryFallback: true); return; }
        RibbonGalleryRenderer.DrawHeading(this, context, text, office: true);
    }
    /// <inheritdoc />
    public override int GetPopupCornerRadius(RibbonTheme theme, int deviceDpi) => Layout.RibbonLayoutEngine.Scale(theme.PopupCornerRadius, deviceDpi);
    /// <inheritdoc />
    protected override void DrawChrome(RibbonPaintContext context, RibbonFill fill, Color border) => DrawRounded(context, fill, border);
    /// <inheritdoc />
    public override void DrawCheckBoxIndicator(RibbonPaintContext context, RibbonCheckBoxItem item) =>
        PaintCheckIndicator(item.EffectiveEnabled ? context : context with { Hot = false, Pressed = false, Focused = false },
            item.CheckState, item.EffectiveEnabled, Layout.RibbonFrameMetrics.Radius(context.Theme.CheckBoxCornerRadius, Layout.RibbonLayoutEngine.Scale(2, context.DeviceDpi), context.DeviceDpi));
    /// <inheritdoc />
    public override void DrawBody(RibbonPaintContext context)
        => RibbonBodyRenderer.DrawBody(this, context, new Layout.RibbonBodyFrameMetrics(context.Theme, context.DeviceDpi, RibbonPresentationResolver.OfficeBody));
    /// <inheritdoc />
    public override void DrawScrollButton(RibbonPaintContext context, bool backward)
        => DrawBodyScrollButton(context, backward);
    /// <inheritdoc />
    public override void DrawTab(RibbonPaintContext context, RibbonTab tab, bool selected)
    {
        var header = RibbonPresentationResolver.Header(context.Theme);
        header.Renderer.DrawTab(this, context, tab, selected, header.ResolveMetrics(context.Theme, context.Density));
    }
    /// <inheritdoc />
    public override Rectangle GetTabIndicatorBounds(RibbonPaintContext context, RibbonTab tab)
    {
        var header = RibbonPresentationResolver.Header(context.Theme);
        return header.Renderer.GetTabIndicatorBounds(context, tab, header.ResolveMetrics(context.Theme, context.Density));
    }
    /// <inheritdoc />
    public override void DrawTabIndicator(RibbonPaintContext context, RibbonTab tab, bool selected)
    {
        var header = RibbonPresentationResolver.Header(context.Theme);
        header.Renderer.DrawTabIndicator(this, context, tab, selected, header.ResolveMetrics(context.Theme, context.Density));
    }
    /// <inheritdoc />
    public override void DrawFileButton(RibbonPaintContext context, RibbonDropDownItem menu)
    {
        if (DrawApplicationOrb(context, menu)) return;
        var header = RibbonPresentationResolver.Header(context.Theme);
        header.Renderer.DrawFileButton(this, context, menu, header.ResolveMetrics(context.Theme, context.Density));
    }
    /// <inheritdoc />
    public override void DrawGroup(RibbonPaintContext context, RibbonGroup group, bool collapsed)
    {
        base.DrawGroup(context, group, collapsed);
        RibbonBodyRenderer.DrawGroupFrame(this, context);
    }
    /// <inheritdoc />
    public override void DrawFocus(RibbonPaintContext context)
    {
        if (context.IsApplicationButtonFocus) { PaintApplicationButtonFocus(context); return; }
        var ink = context.FocusInk;
        if (ink.IsEmpty)
        {
            ink = context.Theme.Accent;
            if (context.Theme.CommandAppearance?.Bevel is not null && context.Theme.HeaderAppearance?.DetailLuminanceLimit is { } limit)
                ink = RibbonFillColors.LimitLuminance(ink, limit);
        }
        PaintRounded(context with { Bounds = Layout.RibbonSharedEffectMetrics.FocusBounds(context) }, Layout.RibbonFrameMetrics.Radius(context.Theme.FocusCornerRadius, Math.Max(1, context.Theme.CornerRadius * context.DeviceDpi / 96), context.DeviceDpi), new(Color.Transparent), ink, Layout.RibbonSharedEffectMetrics.FocusStroke(context));
    }
    /// <inheritdoc />
    public override void DrawKeyTip(RibbonPaintContext context, string keys)
        => RibbonTipRenderer.DrawKeyTip(this, context, keys, office: true);
}
