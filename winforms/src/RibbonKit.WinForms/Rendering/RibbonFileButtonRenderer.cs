using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

internal static class RibbonFileButtonRenderer
{
    internal static RibbonFill OpenFill(RibbonTheme theme)
    {
        if (theme.FileButtonAppearance is not { } a) return theme.HeaderPressed ?? theme.Pressed;
        return a.OpenBackground ?? (theme.IdentityAccent is { } recipe ? recipe.AdaptFill(recipe.FileOpenBackground, theme.Accent, recipe.FileStrength) : RibbonFileButtonAppearanceSettings.Darken(theme.Accent, a.OpenDarkening));
    }
    internal static bool Draw(RibbonRenderer owner, RibbonPaintContext context, RibbonDropDownItem menu)
    {
        if (context.Theme.FileButtonAppearance is not { } a) return false;
        bool enabled = menu.EffectiveEnabled, open = enabled && (menu.IsDropDownOpen || context.FileMenuPreviewOpen) && !context.FileMenuClosing;
        var recipe = context.Theme.IdentityAccent;
        RibbonFill Identity(RibbonFill reference) => recipe!.AdaptFill(reference, context.Theme.Accent, recipe.FileStrength);
        var idle = a.Background ?? (recipe is null ? new RibbonFill(context.Theme.Accent) : Identity(recipe.FileBackground));
        var explicitFill = !enabled ? a.DisabledBackground : open ? a.OpenBackground : context.Pressed ? a.PressedBackground : context.Hot ? a.HoverBackground : a.Background;
        var fill = explicitFill ?? (!enabled ? idle : open ? OpenFill(context.Theme)
            : context.Pressed ? recipe is null ? RibbonFileButtonAppearanceSettings.Darken(context.Theme.Accent, a.PressedDarkening) : Identity(recipe.FilePressedBackground)
            : context.Hot ? recipe is null ? RibbonFileButtonAppearanceSettings.Darken(context.Theme.Accent, a.HoverDarkening) : Identity(recipe.FileHoverBackground) : idle);
        var ink = !enabled ? a.DisabledForeground.IsEmpty ? context.Theme.DisabledColor : a.DisabledForeground
            : open ? a.OpenForeground : context.Pressed ? a.PressedForeground : context.Hot ? a.HoverForeground : a.Foreground;
        if (ink.IsEmpty) ink = a.Foreground;
        if (ink.IsEmpty && a.UseContrastingForeground)
        {
            var background = RibbonFillColors.At(fill, .5);
            if (background.A == 255)
            {
                const double contrastThreshold = .179;
                // A glossy identity ramp can cross the cutoff as its highlights move between states.
                var accent = context.Theme.Accent;
                bool keepLight = a.KeepLightForegroundOnDarkAccent && recipe is not null && explicitFill is null && accent.A == 255
                    && RibbonFillColors.RelativeLuminance(accent) <= contrastThreshold;
                ink = keepLight || RibbonFillColors.RelativeLuminance(background) <= contrastThreshold ? Color.White : Color.Black;
            }
        }
        if (ink.IsEmpty) ink = context.Theme.HeaderTextColor;
        var border = !a.BorderColor.IsEmpty || recipe is null ? a.BorderColor : Identity(new(recipe.FileBorderColor)).Start;
        owner.PaintFilledHeaderState(context with { StatePressed = open || context.Pressed, IsBottomEdgeConnected = a.SquareBottomCorners }, RibbonLayoutEngine.Scale(a.CornerRadius ?? context.Theme.HeaderFilledCornerRadius ?? 0, context.DeviceDpi), fill, enabled ? a.StateChrome : null, border);
        owner.DrawText(context, menu.Text, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping);
        if (enabled && context.Focused)
        {
            var focus = a.ContrastFocusWithFace ? FocusInk(fill, ink) : ink;
            var theme = a.ContrastFocusWithFace
                ? context.Theme with { Accent = focus, Foreground = focus, FocusStrokeWidth = context.Theme.FocusStrokeWidth ?? 1 }
                : context.Theme with { Accent = focus };
            owner.DrawFocus(context with { Theme = theme, FocusInk = focus });
        }
        return true;
    }

    private static Color FocusInk(RibbonFill fill, Color preferred)
    {
        if (!RibbonFillColors.IsOpaque(fill)) return preferred;
        double min = 1, max = 0, contrast = double.MaxValue;
        double ink = RibbonFillColors.RelativeLuminance(preferred);
        void Sample(Color color)
        {
            double value = RibbonFillColors.RelativeLuminance(color);
            min = Math.Min(min, value);
            max = Math.Max(max, value);
            contrast = Math.Min(contrast, (Math.Max(value, ink) + .05) / (Math.Min(value, ink) + .05));
        }
        Sample(fill.Start);
        Sample(fill.End);
        if (fill.IntermediateStops is { } stops)
            foreach (var stop in stops) Sample(stop.Color);
        if (contrast >= 3) return preferred;
        return (min + .05) / .05 >= 1.05 / (max + .05) ? Color.Black : Color.White;
    }
}
