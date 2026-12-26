namespace RibbonKit;

/// <summary>
/// The rendering size of an individual ribbon control.
/// </summary>
public enum RibbonControlSize
{
    /// <summary>Large icon (32px) with the label underneath — full-height button.</summary>
    Large,

    /// <summary>Small icon (16px) with the label to the right — single-row button.</summary>
    Medium,

    /// <summary>Small icon (16px) only — most compact form.</summary>
    Small,
}

/// <summary>
/// The size state of a <see cref="Controls.RibbonGroup"/>, assigned by the adaptive
/// sizing engine as available ribbon width changes.
/// </summary>
public enum RibbonGroupSizeState
{
    /// <summary>Full width — adaptable controls render at their largest declared size.</summary>
    Large,

    /// <summary>Reduced — adaptable controls render at their middle declared size.</summary>
    Medium,

    /// <summary>Most compact in-place form — adaptable controls at their smallest size.</summary>
    Small,

    /// <summary>
    /// The group renders as a single button (icon + name + chevron); its full content
    /// opens in a flyout when clicked — like modern Office.
    /// </summary>
    Collapsed,
}

/// <summary>
/// Where the ribbon renders its <see cref="Controls.Ribbon.QuickAccessItems"/>.
/// </summary>
public enum RibbonQuickAccessPosition
{
    /// <summary>In the tab strip row, right after the application button.</summary>
    TabRow,

    /// <summary>In a full-width row below the ribbon — the classic Office option.</summary>
    BelowRibbon,

    /// <summary>
    /// In the window title bar (requires the ribbon to be hosted in a
    /// <see cref="Controls.RibbonWindow"/>). The ribbon projects the quick-access items
    /// into the window's <see cref="Controls.RibbonWindow.TitleBarContent"/> slot.
    /// </summary>
    TitleBar,
}

/// <summary>
/// The visual design of the <see cref="Controls.Backstage"/> (File menu) chrome.
/// </summary>
public enum RibbonBackstageDesign
{
    /// <summary>
    /// The Office 2013–2019 look: a solid accent-colored navigation column with white
    /// text and a white back arrow. Dark/Black palettes replace the accent slab with their
    /// matching neutral gray.
    /// </summary>
    Classic,

    /// <summary>
    /// The Office 2024 look: a light navigation rail with dark text, rounded item
    /// highlights, and an accent selection bar — matching modern Office.
    /// </summary>
    Modern,

    /// <summary>
    /// The glossy pre-2013 look: a light generation-specific rail with dark text and a glossy
    /// selected-item marker. Its dark/Black counterpart keeps the glass profile in neutral
    /// grayscale. Pairs with the Office 2010 <b>and</b> Office 2007
    /// themes — both are glass generations, and the marker picks up whichever gradient profile the
    /// active theme derives (2010 a smooth gel, 2007 a hard-crease glass), so one value serves both.
    /// Luna Blue uses the same navigation layout with a full-window two-panel surface
    /// and a green Back button under the temporarily blue caption.
    /// </summary>
    Classic2010,

    /// <summary>
    /// A RibbonKit-authored Office 2007 glass interpretation: an optional translucent or opaque
    /// blue rail, hard-crease navigation markers, a glass back button, and a beveled content edge.
    /// This is an alternative full-window File surface, not a claim that Office 2007 shipped a
    /// historical Backstage view.
    /// </summary>
    Glass2007,

    /// <summary>
    /// A RibbonKit-authored classic Office 2007 interpretation: an opaque silver-blue framed
    /// shell, larger navigation rows, gold glass selection, and dense document-oriented content.
    /// This is an optional Backstage concept, not a claim that Office 2007 shipped one.
    /// </summary>
    Classic2007,

    /// <summary>A Crystal full-height glass sidebar beside the document workspace.</summary>
    CrystalSidebar,

    /// <summary>A Crystal floating navigation strip above the document workspace.</summary>
    CrystalFloating,
}

/// <summary>
/// How the sizing engine reduces a <see cref="Controls.RibbonGroup"/> when ribbon
/// width runs out.
/// </summary>
public enum RibbonGroupReductionMode
{
    /// <summary>
    /// Default (Office 2024 behavior): the group goes straight from its full layout to
    /// a single collapsed button whose flyout shows the full content.
    /// </summary>
    Collapse,

    /// <summary>
    /// Controls with a SizeDefinition shrink in place first (Large → Medium → Small),
    /// then the group collapses to a button as the last step.
    /// </summary>
    ResizeThenCollapse,

    /// <summary>
    /// Controls shrink in place only; the group never collapses to a button.
    /// </summary>
    Resize,
}

/// <summary>
/// The shape of the ribbon's application (File) button.
/// </summary>
public enum RibbonApplicationButtonShape
{
    /// <summary>
    /// A rectangular File tab, the theme default outside Office 2007.
    /// </summary>
    Tab,

    /// <summary>
    /// The round Office 2007 orb, which overhangs upward into the title bar and shows a built-in
    /// vector glyph instead of <see cref="RibbonKit.Controls.Ribbon.ApplicationButtonHeader"/>
    /// (that header is a string, so it cannot render inside the circle; it becomes the orb's
    /// accessible name and tooltip instead). Pair it with the Office 2007 theme.
    /// </summary>
    Orb,
}
