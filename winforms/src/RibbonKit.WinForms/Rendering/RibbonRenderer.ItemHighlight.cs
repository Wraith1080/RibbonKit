namespace RibbonKit.WinForms;

public partial class RibbonRenderer
{
    private RibbonTheme? _highlightSource, _highlightTheme;

    // Scope ink and fill to a single painted item. Its command can still appear
    // on the toolbar with a completely different state in the same frame.
    internal RibbonPaintContext HighlightItem(RibbonPaintContext c, bool selected)
    {
        var theme = c.Theme;
        if (!theme.SolidItemHighlight || !(selected || c.Hot || c.Pressed)) return c;
        if (!ReferenceEquals(_highlightSource, theme))
        {
            var fill = new RibbonFill(theme.Accent);
            var ink = RibbonForm.Contrast(theme.Accent);
            _highlightTheme = theme with
            {
                Foreground = ink, SecondaryText = ink, EditorForeground = ink, Surface = theme.Accent,
                Hover = fill, Checked = fill, CheckedHover = fill, Pressed = fill,
                CommandContent = theme.EditorBevel is not null ? theme.CommandContent : (theme.CommandContent ?? new()) with
                {
                    IndicatorBorderColor = ink, CheckMarkColor = ink, RadioDotColor = ink
                },
                CommandAppearance = new()
                {
                    CornerRadius = 0, BorderColor = theme.Accent, SplitSeparatorColor = ink,
                    SplitCompanionBackground = fill
                },
                ApplicationMenuAppearance = (theme.ApplicationMenuAppearance ?? new()) with
                {
                    RowCornerRadius = 0, RowBorderColor = theme.Accent
                },
                BackstageNavigationHover = fill, BackstageNavigationSelected = fill, BackstageMonochromeIcons = true,
                BackstageNavigationForeground = ink, BackstageSelectedForeground = ink, BackstagePressedForeground = ink
            };
            _highlightSource = theme;
        }
        return c with { Theme = _highlightTheme!, FocusInk = _highlightTheme!.Foreground };
    }

    private void HighlightSplitMenu(ref RibbonPaintContext primary, ref RibbonPaintContext arrow, bool selected)
    {
        if (!primary.Theme.SolidItemHighlight) return;
        primary = HighlightItem(primary, selected || arrow.Hot || arrow.Pressed);
        arrow = arrow with { Theme = primary.Theme, FocusInk = primary.FocusInk };
    }
}
