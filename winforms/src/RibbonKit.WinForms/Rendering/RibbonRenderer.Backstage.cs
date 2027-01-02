using System.Drawing.Drawing2D;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

public partial class RibbonRenderer
{
    /// <summary>Gets optional material page shadow clearance in device pixels. Built-in renderers use zero and Office uses a border instead. Solid mode does not reserve this space. Layout and background drawing share this value, clamped to available space and 32 logical pixels.</summary>
    public virtual int GetBackstagePageShadowInset(RibbonTheme theme, int deviceDpi) => 0;
    /// <summary>Gets the page's top/left border width in device pixels for Solid and material modes. The default is zero. Background drawing and the native page inset share this value.</summary>
    public virtual int GetBackstagePageBorderWidth(RibbonTheme theme, int deviceDpi) => RibbonLayoutEngine.Scale(theme.BackstagePageBorderWidth ?? 0, deviceDpi);
    /// <summary>Gets the page's top-left corner radius in device pixels for Solid and material modes. The default is zero. Background drawing and the native page clip share this value; other corners stay square.</summary>
    public virtual int GetBackstagePageCornerRadius(RibbonTheme theme, int deviceDpi) => 0;
    /// <summary>Paints the native Backstage surface and its measured navigation rail.</summary>
    public virtual void DrawBackstageBackground(RibbonPaintContext context, int navigationWidth)
        => PaintBackstageFrame(context, navigationWidth, content =>
        {
            if (context.Theme.BackstageStyle is RibbonBackstageStyle.Office2007 or RibbonBackstageStyle.Luna) BackstageStyleRenderer(context.Theme).DrawBackground(this, content, navigationWidth);
            else DrawNeutralBackstageBackground(content, navigationWidth);
        });
    internal void DrawNeutralBackstageBackground(RibbonPaintContext context, int navigationWidth)
    {
        int width = Math.Clamp(navigationWidth, 0, context.Bounds.Width);
        int shadow = context.WindowBackdrop || context.CompositedText ? RibbonBackstageLayout.PageShadowInset(this, context.Theme, context.DeviceDpi, context.Bounds.Size) : 0;
        PaintFill(context, context.Theme.BackstageNavigationFill);
        var bounds = new Rectangle(context.Bounds.X + width, context.Bounds.Y + shadow, context.Bounds.Width - width, Math.Max(0, context.Bounds.Height - shadow));
        bounds = context.Directional(bounds);
        if (shadow > 0 && bounds.Width > 0 && bounds.Height > 0)
        {
            var state = context.Graphics.Save();
            try
            {
                context.Graphics.SetClip(context.Bounds, CombineMode.Intersect);
                _shadow.Draw(context.Graphics, bounds, 0, shadow, context.Theme.BodyShadowColor);
            }
            finally { context.Graphics.Restore(state); }
        }
        using var page = new SolidBrush(context.Theme.BackstagePageColor);
        context.Graphics.FillRectangle(page, bounds);
        int stroke = RibbonBackstageLayout.PageBorderWidth(this, context.Theme, context.DeviceDpi, bounds.Size);
        if (stroke > 0)
        {
            using var border = new SolidBrush(BackstagePageBorder(context.Theme));
            context.Graphics.FillRectangle(border, bounds.Left, bounds.Top, bounds.Width, stroke);
            context.Graphics.FillRectangle(border, context.RightToLeft ? bounds.Right - stroke : bounds.Left, bounds.Top, stroke, bounds.Height);
        }
    }
    /// <summary>Paints a native navigation button using shared state and geometry. A null item denotes the Back button.</summary>
    public virtual void DrawBackstageEntry(RibbonPaintContext context, RibbonItem? item, bool selected)
    {
        if (item is null && context.Theme.BackstageStyle == RibbonBackstageStyle.Office2007) { DrawWorkspaceReturn(context); return; }
        if (item is null && BackstageStyleRenderer(context.Theme) is RibbonBackstageLunaRenderer luna) { luna.DrawBack(this, context); return; }
        bool enabled = item?.EffectiveEnabled ?? true;
        if (!enabled) context = context with { Hot = false, Pressed = false, Focused = false };
        int S(int value) => RibbonLayoutEngine.Scale(value, context.DeviceDpi);
        // Each entry replaces its rail pixels. Source-over would apply the tint
        // again when composing a navigation image for motion, darkening rows.
        var mode = context.Graphics.CompositingMode;
        try
        {
            if (context.CompositedText) context.Graphics.CompositingMode = CompositingMode.SourceCopy;
            PaintFill(context, context.Theme.BackstageNavigationFill);
        }
        finally { context.Graphics.CompositingMode = mode; }
        if (item is RibbonMenuSeparatorItem separator)
        { DrawMenuSeparator(context with { Hot = false, Pressed = false, Focused = false, IsBackstageMenuSeparator = true }, separator); PaintBackstageDividerShadow(context); return; }
        if (enabled && item is not null) context = HighlightItem(context, selected);
        var pressedForeground = context.Theme.BackstagePressedForeground;
        var color = context.Pressed && (item is not null || context.Theme.BackstageFullWidthNavigation) && !pressedForeground.IsEmpty ? pressedForeground
            : !enabled ? context.Theme.BackstageDisabledForeground.IsEmpty ? context.Theme.DisabledColor : context.Theme.BackstageDisabledForeground
            : selected ? context.Theme.BackstageSelectedForeground.IsEmpty ? context.Theme.Accent : context.Theme.BackstageSelectedForeground : context.Theme.BackstageNavigationInk;
        if (item is null)
        {
            var appearance = context.Theme.BackstageAppearance;
            int diameter = Math.Max(0, Math.Min(context.Bounds.Width, context.Bounds.Height) - 2 * S(appearance?.BackVisualInset ?? 2));
            var circle = new Rectangle(context.Bounds.Left + (context.Bounds.Width - diameter) / 2,
                context.Bounds.Top + (context.Bounds.Height - diameter) / 2, diameter, diameter);
            var fill = context.Pressed || context.Hot
                ? context.Theme.BackstageFullWidthNavigation ? context.Pressed ? context.Theme.BackstageSelectedFill : context.Theme.BackstageHoverFill
                    : context.WindowBackdrop || context.CompositedText ? BackdropStateFill(context, context.Pressed) : context.Pressed ? context.Theme.Pressed : context.Theme.Hover
                : new RibbonFill(Color.Transparent);
            PaintRounded(context with { Bounds = circle }, RibbonFrameMetrics.Radius(context.Theme.BackstageBackButtonCornerRadius, diameter / 2, context.DeviceDpi), fill,
                context.Focused && context.Theme.BackstageNavigationForeground.IsEmpty ? context.Theme.Accent : color,
                appearance?.BackOutlineWidth is { } outline ? RibbonLayoutEngine.Scale(outline, context.DeviceDpi) : Math.Max(1, RibbonLayoutEngine.Scale(1.5, context.DeviceDpi)));
            var saved = context.Graphics.Save();
            try
            {
                context.Graphics.SetClip(context.Bounds, CombineMode.Intersect);
                context.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                float stroke = appearance?.BackGlyphStrokeWidth is { } authoredStroke ? (float)(authoredStroke * context.DeviceDpi / 96d) : Math.Max(1f, 1.5f * context.DeviceDpi / 96f);
                double scale = appearance?.BackGlyphScale ?? 1;
                if (stroke > 0 && scale > 0)
                {
                    using var pen = new Pen(color, stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
                    float x = context.Bounds.Left + context.Bounds.Width / 2f, y = context.Bounds.Top + context.Bounds.Height / 2f;
                    int head = RibbonLayoutEngine.Scale(5 * scale, context.DeviceDpi), tail = RibbonLayoutEngine.Scale(6 * scale, context.DeviceDpi);
                    if (context.RightToLeft) { head = -head; tail = -tail; }
                    using var arrow = new GraphicsPath();
                    arrow.AddLines(new PointF[] { new(x, y - head), new(x - head, y), new(x, y + head) });
                    arrow.StartFigure();
                    arrow.AddLine(x - head, y, x + tail, y);
                    context.Graphics.DrawPath(pen, arrow);
                }
            }
            finally { context.Graphics.Restore(saved); }
        }
        else
        {
            var presentation = RibbonPresentationResolver.Backstage(context.Theme);
            presentation.Renderer.DrawEntryState(this, context, selected);
            if (selected && context.Theme.BackstageSelectionIndicatorVisible)
            {
                var appearance = context.Theme.BackstageAppearance;
                var marker = new Rectangle(context.Bounds.Left + S(appearance?.MarkerLeftInset ?? 2), context.Bounds.Top + S(appearance?.MarkerTopInset ?? 10),
                    S(appearance?.MarkerWidth ?? 3), Math.Max(1, context.Bounds.Height - S((appearance?.MarkerTopInset ?? 10) + (appearance?.MarkerBottomInset ?? 10))));
                var saved = context.Graphics.Save();
                try
                {
                    context.Graphics.SetClip(context.Bounds, CombineMode.Intersect);
                    var ink = appearance is null || appearance.MarkerColor.IsEmpty ? context.Theme.Accent : appearance.MarkerColor;
                    PaintRounded(context with { Bounds = context.Directional(marker) }, RibbonFrameMetrics.Radius(context.Theme.NavigationMarkerCornerRadius, marker.Width / 2, context.DeviceDpi), new(ink), Color.Transparent, 0);
                }
                finally { context.Graphics.Restore(saved); }
            }
            var metrics = presentation.ResolveMetrics(context.Theme, context.Density);
            bool tileMode = item.Parent is RibbonBackstage { NavigationItemLayout: RibbonBackstageNavigationItemLayout.IconAboveText };
            bool square = !context.BackstageCompactNavigation && RibbonBackstageLayout.WantsSquare(item);
            bool centerLabel = !context.BackstageCompactNavigation && (square || tileMode || item is RibbonBackstageOverflow);
            var image = item.Image ?? (tileMode || item.BackstageNavigationLayout == RibbonBackstageEntryLayout.IconAboveText ? item.LargeImage : null);
            bool hasArtwork = item.Icon is not null || image is not null;
            Rectangle icon, text;
            if (square && hasArtwork)
            {
                var bounds = context.Bounds;
                int padding = Math.Min(S(metrics.TrailingPadding), bounds.Width / 2);
                int textHeight = item.Text.Length == 0 ? 0 : Math.Min(context.Font.Height, bounds.Height);
                int space = bounds.Height - textHeight;
                int gap = textHeight == 0 ? 0 : Math.Min(S(metrics.IconTextGap), space / 3);
                int preferredIconSize = context.Theme.BackstageNavigationIconSize is int authoredSize
                    ? S(authoredSize)
                    : Math.Clamp(bounds.Width * 3 / 10, S(32), S(80));
                int iconSize = Math.Min(preferredIconSize, Math.Min(bounds.Width - 2 * padding, space - gap));
                int top = bounds.Top + (space - iconSize - gap) / 2;
                icon = new(bounds.Left + (bounds.Width - iconSize) / 2, top, iconSize, iconSize);
                text = new(bounds.Left + padding, icon.Bottom + gap, bounds.Width - 2 * padding, textHeight);
            }
            else
            {
                var bounds = context.Bounds;
                int iconInset = Math.Min(S(metrics.IconInset), bounds.Width);
                int iconSize = Math.Min(S(metrics.IconSize), Math.Min(Math.Max(0, bounds.Width - iconInset), bounds.Height));
                int trailing = S(metrics.TrailingPadding), leading = S(metrics.TextOffset);
                // Recover the empty icon lane for longer text-only commands in a narrow rail.
                if (!hasArtwork && !centerLabel && context.Theme.BackstageStyle == RibbonBackstageStyle.Luna &&
                    TextRenderer.MeasureText(item.Text, context.Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width > bounds.Width - leading - trailing)
                    leading = iconInset;
                if (centerLabel)
                {
                    // Equal gutters center the label in the rail while the
                    // icon stays at the leading edge of an authored row.
                    int reserved = hasArtwork ? Math.Max(leading, iconInset + iconSize) : 0;
                    int padding = Math.Min(Math.Max(trailing, reserved), Math.Max(0, (bounds.Width - context.Font.Height) / 2));
                    iconSize = Math.Min(iconSize, Math.Max(0, padding - iconInset));
                    leading = trailing = padding;
                }
                icon = new(bounds.Left + iconInset, bounds.Top + (bounds.Height - iconSize) / 2, iconSize, iconSize);
                int right = Math.Max(bounds.Left, bounds.Right - trailing);
                text = Rectangle.FromLTRB(Math.Min(right, bounds.Left + leading), bounds.Top, right, bounds.Bottom);
            }
            icon = context.Directional(icon);
            text = context.Directional(text);
            if (context.Theme.BackstageMonochromeIcons) DrawBackstageSilhouette(context, item.Icon, image, icon, color, enabled);
            else if (icon.Width > 0 && icon.Height > 0)
            {
                if (item.Icon is { } vector) vector.Draw(context.Graphics, icon, new(context.DeviceDpi, color, enabled));
                else if (image is not null) context.Graphics.DrawImage(image, icon);
            }
            DrawText(context with { Bounds = text }, item.Text, color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding |
                (centerLabel ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
        }
        if (context.Focused && item is not null) DrawFocus(context.Theme.BackstageNavigationForeground.IsEmpty ? context
            : context with { Theme = context.Theme with { Accent = context.Theme.BackstageNavigationInk } });
        PaintBackstageDividerShadow(context);
    }

    private static void DrawBackstageSilhouette(RibbonPaintContext context, IRibbonIcon? vector, Image? image, Rectangle bounds, Color color, bool enabled)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || vector is null && image is null) return;
        // Render vectors at this monitor's exact device size before applying the
        // same alpha mask as WPF. Borrowed rich icons/images remain unchanged.
        using var source = new Bitmap(bounds.Width, bounds.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(source))
        {
            if (vector is not null) vector.Draw(graphics, new(Point.Empty, bounds.Size), new(context.DeviceDpi, color, enabled));
            else graphics.DrawImage(image!, new Rectangle(Point.Empty, bounds.Size));
        }
        using var attributes = new System.Drawing.Imaging.ImageAttributes();
        attributes.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix(new float[][]
        {
            [0, 0, 0, 0, 0], [0, 0, 0, 0, 0], [0, 0, 0, 0, 0],
            [0, 0, 0, color.A / 255f, 0], [color.R / 255f, color.G / 255f, color.B / 255f, 0, 1]
        }));
        context.Graphics.DrawImage(source, bounds, 0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
    }
}
