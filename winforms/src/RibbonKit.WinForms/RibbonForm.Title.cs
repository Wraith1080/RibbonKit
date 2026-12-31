namespace RibbonKit.WinForms;

public partial class RibbonForm
{
    private Font? _captionFontSource, _boldCaptionFont;
    private Font CaptionFont
    {
        get
        {
            if (LunaWindow is null || Font.Bold) return Font;
            if (!ReferenceEquals(_captionFontSource, Font))
            {
                _boldCaptionFont?.Dispose();
                _boldCaptionFont = new Font(Font, Font.Style | FontStyle.Bold);
                _captionFontSource = Font;
            }
            return _boldCaptionFont!;
        }
    }

    private RibbonCaptionTitleMotion? _captionTitleMotion;
    private Rectangle? _captionTitleOverride, _normalCaptionTitle;
    private bool _captionTitleClosing;
    internal RibbonCaptionTitleMotion? CaptionTitleMotion => _captionTitleMotion;
    internal bool IsCaptionTitleAnimating => _captionTitleMotion?.IsRunning == true;
    internal Rectangle CaptionTitleDrawingBounds(RibbonControl ribbon) => _captionTitleMotion?.Current ?? _captionTitleOverride ?? CaptionTitleTarget(ribbon);
    private Rectangle CaptionTitleTarget(RibbonControl ribbon)
    {
        var box = CaptionTextBounds(ribbon);
        int width = Math.Min(box.Width, TextRenderer.MeasureText(Text, CaptionFont, Size.Empty,
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width);
        int left = ribbon.IsBackstageOpen && ribbon.BackstageCaptionPolicy.CenterTitle ? box.Left + (box.Width - width) / 2 : CaptionIsRtl ? box.Right - width : box.Left;
        return new(left, box.Top, width, box.Height);
    }
    internal void BeginBackstageTitle(RibbonControl ribbon, bool opening, bool allowMotion = true)
    {
        var captionPolicy = ribbon.BackstageCaptionPolicy;
        if (!ribbon.HasWindowCaption || !captionPolicy.CenterTitle) { SnapCaptionTitle(); return; }
        var motionPolicy = ribbon.BackstageMotionPolicy;
        var from = CaptionTitleDrawingBounds(ribbon);
        if (opening && !ribbon.IsBackstageOpen) _normalCaptionTitle = CaptionTitleTarget(ribbon);
        _captionTitleClosing = !opening;
        // Called before changing visibility, so measure the requested target
        // explicitly. The final normal layout is retargeted after QAT returns.
        var box = opening && captionPolicy.CenterTitle ? CenteredCaptionTextBounds() : CaptionTextBounds(ribbon);
        int width = Math.Min(box.Width, TextRenderer.MeasureText(Text, CaptionFont, Size.Empty,
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width);
        var target = opening
            ? new Rectangle(box.Left + (box.Width - width) / 2, 0, width, CaptionHeight)
            : _normalCaptionTitle ?? CaptionTitleTarget(ribbon);
        // Match Backstage's short arrival/departure slide, without fading ink.
        // Place most of the distance immediately, then ease the remaining travel.
        from = motionPolicy.InitialTitleBounds(from, target);
        StartCaptionTitle(ribbon, from, target, allowMotion, motionPolicy);
    }
    internal void RetargetClosedTitle(RibbonControl ribbon, bool allowMotion = true)
    {
        if (!ribbon.BackstageCaptionPolicy.CenterTitle) { SnapCaptionTitle(); return; }
        var from = CaptionTitleDrawingBounds(ribbon);
        _captionTitleClosing = false;
        StartCaptionTitle(ribbon, from, CaptionTitleTarget(ribbon), allowMotion, ribbon.BackstageMotionPolicy);
    }
    private void StartCaptionTitle(RibbonControl ribbon, Rectangle from, Rectangle target, bool allowMotion, RibbonBackstageMotionPolicy policy)
    {
        _captionTitleMotion?.Dispose(); _captionTitleMotion = null;
        bool animate = allowMotion && policy.PaneDuration > 0 && from != target && ribbon.AnimationLevel != RibbonAnimationLevel.None && ribbon.Motion.SystemEnabled
            && ribbon.CanAnimatePopupOpening && Visible && WindowState != FormWindowState.Minimized && !IsDisposed && !Disposing;
        _captionTitleOverride = animate || _captionTitleClosing ? from : null;
        if (animate) _captionTitleMotion = new(this, ribbon, from, target, policy);
        else if (_captionTitleClosing) _captionTitleOverride = target;
    }
    internal void CompleteCaptionTitleMotion(RibbonCaptionTitleMotion motion)
    {
        if (!ReferenceEquals(_captionTitleMotion, motion)) return;
        _captionTitleOverride = _captionTitleClosing ? motion.Current : null;
        _captionTitleMotion = null; motion.Dispose(); InvalidateCaption();
    }
    internal void SnapCaptionTitle()
    {
        _captionTitleMotion?.Dispose(); _captionTitleMotion = null;
        _captionTitleOverride = null; _captionTitleClosing = false;
        if (!IsDisposed && !Disposing && IsHandleCreated) InvalidateCaption();
    }
}
