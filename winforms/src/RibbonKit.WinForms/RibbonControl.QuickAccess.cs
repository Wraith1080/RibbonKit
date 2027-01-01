using System.ComponentModel;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

public partial class RibbonControl
{
    private bool _quickAccessVisible = true;
    private RibbonQuickAccessPosition _quickAccessPosition;
    private RibbonQuickAccessIconAppearance _quickAccessIconAppearance;
    private int _quickAccessMaxWidth = 240;
    internal RibbonQuickAccessOverflow QuickAccessOverflow { get; private set; } = null!;

    /// <summary>Gets the owned toolbar declarations. References borrow commands; directly declared buttons and toggles belong only to this toolbar.</summary>
    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public RibbonQuickAccessCollection QuickAccessItems { get; }
    /// <summary>Gets or sets toolbar visibility without discarding its order or placement.</summary>
    [Category("Appearance"), Bindable(true), DefaultValue(true)]
    public bool QuickAccessVisible
    {
        get => _quickAccessVisible;
        set { VerifyAccess(); if (_quickAccessVisible == value) return; _quickAccessVisible = value; ModelChanged(); QuickAccessVisibleChanged?.Invoke(this, EventArgs.Empty); }
    }
    /// <summary>Occurs after toolbar visibility changes.</summary>
    public event EventHandler? QuickAccessVisibleChanged;
    /// <summary>Gets or sets the toolbar's requested placement.</summary>
    [Category("Appearance"), Bindable(true), DefaultValue(RibbonQuickAccessPosition.TabRow)]
    public RibbonQuickAccessPosition QuickAccessPosition
    {
        get => _quickAccessPosition;
        set
        {
            VerifyAccess(); if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value)); if (_quickAccessPosition == value) return;
            if (CanAnimateQuickAccess(value))
            {
                Motion.Change(true, () => QuickAccessPosition = value, captionToolbar: MovesCaptionQuickAccess(value));
                return;
            }
            _quickAccessPosition = value; ModelChanged(); QuickAccessPositionChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Occurs after toolbar placement changes.</summary>
    public event EventHandler? QuickAccessPositionChanged;
    /// <summary>Gets or sets the icon appearance on colored title-bar and tab-row toolbars.</summary>
    [Category("Appearance"), Bindable(true), DefaultValue(RibbonQuickAccessIconAppearance.Original)]
    public RibbonQuickAccessIconAppearance QuickAccessIconAppearance
    {
        get => _quickAccessIconAppearance;
        set
        {
            VerifyAccess();
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            if (_quickAccessIconAppearance == value) return;
            SettleMotion();
            _quickAccessIconAppearance = value;
            Invalidate();
            QuickAccessIconAppearanceChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Occurs after the toolbar icon appearance changes.</summary>
    public event EventHandler? QuickAccessIconAppearanceChanged;
    /// <summary>Gets or sets the logical width cap beside the tabs or in a supported caption. The below-ribbon row uses the full available width.</summary>
    [Category("Layout"), DefaultValue(240)]
    public int QuickAccessMaxWidth
    {
        get => _quickAccessMaxWidth;
        set { VerifyAccess(); if (value < RibbonQuickAccess.ButtonWidth) throw new ArgumentOutOfRangeException(nameof(value)); if (_quickAccessMaxWidth == value) return; _quickAccessMaxWidth = value; ModelChanged(); }
    }
    internal bool HasQuickAccess => QuickAccessVisible && QuickAccessItems.Any(e => e.Visible);
    private bool CanAnimateQuickAccess(RibbonQuickAccessPosition position) => position != QuickAccessPosition && HasQuickAccess &&
        AnimationLevel != RibbonAnimationLevel.None && _motion?.Changing != true && _updateDepth == 0;
    private bool MovesCaptionQuickAccess(RibbonQuickAccessPosition position) => HasWindowCaption &&
        (EffectiveQuickAccessPosition == RibbonQuickAccessPosition.TitleBar || position == RibbonQuickAccessPosition.TitleBar);
    internal bool ShowQuickAccess => HasQuickAccess && (!IsBackstageOpen || BackstageKeepsHeaders || RestoringLunaCaption || EffectiveQuickAccessPosition != RibbonQuickAccessPosition.TitleBar);
    internal bool JoinBelowRibbonQuickAccess => HasQuickAccess && QuickAccessPosition == RibbonQuickAccessPosition.BelowRibbon && RibbonBodyFrameMetrics.JoinQuickAccess(Theme, Painter);
    internal int QuickAccessHeight => HasQuickAccess && QuickAccessPosition == RibbonQuickAccessPosition.BelowRibbon ? RibbonLayoutEngine.Scale(RibbonDensityMetrics.For(Density).QuickAccessRow, DeviceDpi) : 0;
    private RibbonTheme QuickAccessPaintTheme(bool composited)
    {
        var theme = EffectiveQuickAccessPosition switch
        {
            RibbonQuickAccessPosition.TitleBar => WindowHost!.CaptionTheme(Theme, composited),
            RibbonQuickAccessPosition.TabRow => HeaderPaintTheme(composited, chrome: true),
            _ => Theme
        };
        return composited && ReferenceEquals(theme, Theme) ? WindowPaintTheme : theme;
    }
    internal static bool IsQuickAccessMotionTarget(RibbonTarget target) =>
        (target.Kind is TargetKind.QuickAccess or TargetKind.QuickAccessOverflow) && target.Element is not RibbonSimplifiedMore;

    internal Bitmap CaptureQuickAccessMotion(Rectangle strip)
    {
        var image = new Bitmap(strip.Width, strip.Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        try
        {
            using var buffer = new RibbonBackdropBuffer();
            using var output = Graphics.FromImage(image);
            bool composited = HasWindowBackdrop;
            var theme = QuickAccessPaintTheme(composited);
            buffer.Paint(output, strip.Size, strip.Height, Color.Transparent, graphics =>
            {
                var context = new RibbonPaintContext(graphics, Rectangle.Empty, theme, Font, DeviceDpi)
                { Density = Density, RightToLeft = IsRtl, CompositedText = composited, PreserveTextAlpha = true };
                foreach (var target in Snapshot.Targets)
                {
                    if (!IsQuickAccessMotionTarget(target) || target.DropDownPart || target.VisibleBounds.IsEmpty) continue;
                    var bounds = target.Bounds; bounds.Offset(-strip.X, -strip.Y);
                    var clip = target.Clip; clip.Offset(-strip.X, -strip.Y);
                    var state = graphics.Save();
                    try
                    {
                        graphics.SetClip(Rectangle.Intersect(new(Point.Empty, strip.Size), clip));
                        PaintQuickAccessTarget(TargetPaintContext(context, target, bounds), target, SplitArrow(target));
                    }
                    finally { graphics.Restore(state); }
                }
            }, copyToDestination: false);
            output.DrawImageUnscaled(buffer.Image, Point.Empty);
            return image;
        }
        catch { image.Dispose(); throw; }
    }

    private void PaintQuickAccessTarget(RibbonPaintContext context, RibbonTarget target, RibbonTarget? arrow)
    {
        if (QuickAccessIconAppearance != RibbonQuickAccessIconAppearance.Original && !SystemInformation.HighContrast &&
            WindowHost is { } host && HasWindowCaption &&
            (EffectiveQuickAccessPosition == RibbonQuickAccessPosition.TitleBar ||
             EffectiveQuickAccessPosition == RibbonQuickAccessPosition.TabRow && host.AeroFrameSettings is not { SeparateTabBand: true } &&
             (Theme.ExtendTitleBarColorToHeader || host.AeroFrameSettings is not null)))
        {
            var surface = host.QuickAccessIconBackground(Theme, context.CompositedText);
            if (!surface.IsEmpty)
                context = context with { QuickAccessIconAppearance = QuickAccessIconAppearance, QuickAccessIconBackground = surface };
        }
        if (target.Kind == TargetKind.QuickAccess && target.Element is RibbonQuickAccessDropDownReference split && arrow is not null)
        {
            var arrowBounds = arrow.Bounds;
            arrowBounds.Offset(context.Bounds.X - target.Bounds.X, context.Bounds.Y - target.Bounds.Y);
            Painter.DrawQuickAccessSplitItem(context, context with
            {
                Bounds = arrowBounds,
                Hot = target.Enabled && _hotDropDown && ReferenceEquals(target.Element, _hot),
                Pressed = target.Enabled && _pressedDropDown && ReferenceEquals(target.Element, _pressed),
                Focused = target.Enabled && _focusedDropDown && _keyboardFocusCues && Focused && ReferenceEquals(target.Element, _focused)
            }, split, false);
        }
        else if (target.Kind == TargetKind.QuickAccess)
            Painter.DrawQuickAccessItem(context, target.Element!, false);
        else
            Painter.DrawQuickAccessOverflow(context with { Pressed = context.Pressed || target.Enabled && _popups.IsExpanded(target.Element ?? QuickAccessOverflow) });
    }
    internal void ActivateQuickAccess(RibbonElement entry, Control opener, Rectangle anchor, bool dropDownPart = false)
    {
        if (!RibbonQuickAccess.Available(entry)) return;
        if (entry is RibbonQuickAccessGroupReference group)
        {
            _popups.Toggle(group, opener, anchor);
            return;
        }
        if (entry is RibbonQuickAccessComboBoxReference reference)
        {
            ExitKeyTips(false);
            _editors.OpenQuickAccess(reference, opener, anchor);
            return;
        }
        if (entry is RibbonQuickAccessDropDownReference menu && (menu.Source is not RibbonSplitButtonItem || dropDownPart))
        {
            _popups.Toggle(menu, opener, anchor);
            return;
        }
        var command = RibbonQuickAccess.Command(entry)!;
        bool keepPopup = KeepStatePopupOpen(command, opener, entry);
        var popupBeforeClick = _popups.Top;
        command.PerformClick();
        if (!keepPopup && ReferenceEquals(popupBeforeClick, _popups.Top)) _popups.CloseAll(false);
        ExitKeyTips(false);
    }
    private bool KeepStatePopupOpen(RibbonItem command, Control? opener, RibbonElement? entry = null)
    {
        var surface = opener as RibbonPopupSurface ?? _popups.Top;
        if (surface is null) return false;
        bool menuCheckBox = command is RibbonCheckBoxItem && surface.MenuSource is not null && !surface.IsApplicationMenu;
        if (surface.GroupSource is null && surface.OwnerElement is not RibbonQuickAccessOverflow && !menuCheckBox
            || command is not (RibbonToggleItem or RibbonCheckBoxItem or RibbonRadioButtonItem or RibbonSplitButtonItem { CheckOnClick: true })) return false;
        var focused = entry ?? command;
        if (!surface.Targets.Any(target => ReferenceEquals(target.Element, focused) && target.Enabled)) return false;
        // State changes keep their command container open, independently of
        // whether a group is collapsed, in More Commands or retained by QAT.
        // Ordinary/nested menu checkboxes also keep their current menu open;
        // other menu choices retain their existing dismissal policy.
        // A command callback can still close or replace that container itself.
        surface.FocusElement(focused);
        return true;
    }
}
