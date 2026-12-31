using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

public partial class RibbonRenderer
{
    /// <summary>Paints the Application Menu's measured columns and fixed footer using shared menu surface and border roles. Native application content keeps its own styling.</summary>
    public virtual void DrawApplicationMenuBackground(RibbonPaintContext context, Rectangle navigation, Rectangle pane, Rectangle footer)
        => RibbonApplicationMenuSurfaceRenderer.DrawBackground(this, context, navigation, pane, footer);
    internal static Rectangle ApplicationFrame(Rectangle bounds, Rectangle navigation, bool rightToLeft = false)
    {
        int inset = (rightToLeft ? bounds.Right - navigation.Right : navigation.Left - bounds.Left) - 1;
        return new(bounds.Left + inset, navigation.Top - 1, Math.Max(1, bounds.Width - 2 * inset), navigation.Height + 2);
    }
    private void DrawApplicationMenuHeader(RibbonPaintContext context, string text)
        => RibbonApplicationMenuSurfaceRenderer.DrawHeader(this, context, text);
    private RibbonTheme? _footerSource, _footerTheme;
    private RibbonPaintContext ApplicationFooter(RibbonPaintContext c)
    {
        if (c.ApplicationMenuPart != RibbonApplicationMenuPart.Footer || c.Theme.LunaMenu is not { } band) return c;
        if (!ReferenceEquals(_footerSource, c.Theme))
        {
            _footerSource = c.Theme;
            _footerTheme = c.Theme with
            {
                Foreground = Color.White, SecondaryText = Color.White, DisabledForeground = band.DisabledInk,
                Hover = band.Hover, Pressed = band.Pressed, Checked = band.Pressed, CheckedHover = band.Pressed,
                ApplicationMenuAppearance = (c.Theme.ApplicationMenuAppearance ?? new()) with { Foreground = Color.Empty }
            };
        }
        return c with { Theme = _footerTheme!, FocusInk = Color.White };
    }
    private void DrawApplicationMenuItem(RibbonPaintContext context, RibbonItem item)
    {
        context = ApplicationFooter(context);
        bool enabled = item.EffectiveEnabled; context = EnabledContext(context, enabled);
        var bounds = context.Bounds; bool footer = context.ApplicationMenuPart == RibbonApplicationMenuPart.Footer;
        if (item is RibbonMenuSeparatorItem separator) { DrawMenuSeparator(context, separator); return; }
        bool check = item is RibbonToggleItem { Checked: true } or RibbonCheckBoxItem { Checked: true } or RibbonRadioButtonItem { Checked: true } or RibbonSplitButtonItem { Checked: true };
        bool open = enabled && item is RibbonDropDownItem { IsDropDownOpen: true };
        if (enabled && !footer) context = HighlightItem(context, check || open);
        RibbonApplicationMenuChromeRenderer.DrawItemState(this, context, footer, check, open);
        var ink = ApplicationMenuContentTheme(context.Theme, context.Hot || context.Pressed || check || open);
        RibbonApplicationMenuContentRenderer.Draw(this, context with { Theme = ink }, item, arrow: true);
    }
    private static RibbonTheme ApplicationMenuContentTheme(RibbonTheme theme, bool highlighted) =>
        !highlighted && theme.ApplicationMenuAppearance is { Foreground.IsEmpty: false } appearance
            ? theme with { Foreground = appearance.Foreground, SecondaryText = appearance.SecondaryForeground, DisabledForeground = appearance.DisabledForeground }
            : theme;
    internal void PaintApplicationMenuImage(RibbonPaintContext context, RibbonItem item, RibbonItemSize size) => DrawItemImage(context, item, size);
    private void DrawApplicationMenuSplit(RibbonPaintContext primary, RibbonPaintContext dropDown, RibbonSplitButtonItem item)
    {
        primary = ApplicationFooter(primary); dropDown = ApplicationFooter(dropDown);
        primary = EnabledContext(primary, item.EffectiveEnabled); dropDown = EnabledContext(dropDown, item.EffectiveEnabled);
        if (item.EffectiveEnabled && primary.ApplicationMenuPart != RibbonApplicationMenuPart.Footer)
            HighlightSplitMenu(ref primary, ref dropDown, item.Checked || item.IsDropDownOpen);
        var whole = primary with { Bounds = Rectangle.Union(primary.Bounds, dropDown.Bounds), Hot = false, Pressed = false, Focused = false };
        bool footer = primary.ApplicationMenuPart == RibbonApplicationMenuPart.Footer;
        bool open = item.EffectiveEnabled && item.IsDropDownOpen;
        RibbonApplicationMenuChromeRenderer.DrawSplitState(this, primary, dropDown, item.Checked, open, footer);
        bool rowHot = primary.Hot || dropDown.Hot;
        var primaryInk = ApplicationMenuContentTheme(whole.Theme, primary.Pressed || rowHot || open || item.Checked);
        RibbonApplicationMenuContentRenderer.Draw(this, whole with { Theme = primaryInk }, item, arrow: false);
        var arrowInk = ApplicationMenuContentTheme(dropDown.Theme, dropDown.Pressed || rowHot || open);
        DrawSubmenuArrow(dropDown, item.EffectiveEnabled ? arrowInk.SecondaryText : arrowInk.DisabledColor);
        if (primary.Focused) DrawFocus(primary); if (dropDown.Focused) DrawFocus(dropDown);
    }
    internal bool DrawApplicationFileButton(RibbonPaintContext context, RibbonDropDownItem menu)
    {
        if (!menu.EffectiveEnabled || !menu.IsDropDownOpen || context.FileMenuClosing || menu.Ribbon?.FileMenuMode != RibbonFileMenuMode.CommandMenu) return false;
        var appearance = context.Theme.HeaderAppearance;
        int inset = appearance?.FileHighlightInset is { } authored ? Math.Min(RibbonLayoutEngine.Scale(authored, context.DeviceDpi), Math.Max(0, (Math.Min(context.Bounds.Width, context.Bounds.Height) - 1) / 2)) : RibbonLayoutEngine.Scale(3, context.DeviceDpi);
        var bounds = Rectangle.Inflate(context.Bounds, -inset, -inset);
        var fill = appearance?.FileHighlightBackground ?? new(context.Theme.Accent);
        PaintRounded(context with { Bounds = bounds }, RibbonFrameMetrics.Radius(context.Theme.ApplicationMenuFileButtonCornerRadius, RibbonLayoutEngine.Scale(3, context.DeviceDpi), context.DeviceDpi), fill, Color.Transparent, 0);
        static double Channel(byte channel) { double v = channel / 255d; return v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4); }
        var accent = fill.Start;
        var foreground = appearance is not null && !appearance.FileHighlightForeground.IsEmpty ? appearance.FileHighlightForeground
            : .2126 * Channel(accent.R) + .7152 * Channel(accent.G) + .0722 * Channel(accent.B) > .179 ? Color.Black : Color.White;
        DrawText(context with { Bounds = bounds }, menu.Text, foreground, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        if (context.Focused) DrawFocus(context with { Bounds = bounds }); return true;
    }
}
