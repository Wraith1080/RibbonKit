using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

public partial class RibbonForm
{
    private RibbonWindowFrameAppearance _frameAppearance;
    private Color _aeroFrameTint = Color.Empty;
    private float _aeroFrameTintIntensity = .16f;
    private int? _aeroBorder;
    private int _priorAeroBorder;
    private RibbonTheme? _solidClientBorderTheme;
    private Color _solidClientBorderTitleColor, _solidClientBorder;
    private RibbonBackdropBuffer? _aeroSideBuffer, _aeroBottomBuffer;
    private RibbonAeroChildClipping? _aeroChildClipping;
    private int AeroFrameInset => WindowState == FormWindowState.Normal && AeroFrameSettings is { } frame
        ? RibbonLayoutEngine.Scale(frame.RestoredFrameThickness, DeviceDpi) : 0;
    internal Rectangle AeroContentBounds => InsetAeroFrame(ClientRectangle);
    internal Rectangle CaptionHostBounds => new(AeroContentBounds.Left, 0, AeroContentBounds.Width, CaptionHeight);

    private Rectangle InsetAeroFrame(Rectangle bounds)
    {
        int inset = AeroFrameInset;
        int side = Math.Clamp(inset, 0, Math.Max(0, (bounds.Width - 1) / 2));
        int bottom = Math.Clamp(inset, 0, Math.Max(0, bounds.Height - 1));
        return new(bounds.Left + side, bounds.Top, bounds.Width - 2 * side, bounds.Height - bottom);
    }

    /// <summary>Gets or sets the requested frame appearance. Standard is the default and Reset value. Aero is applied only when the associated theme supplies an Aero palette. The native Backdrop preference is independent.</summary>
    [Category("Appearance"), DisplayName("Aero Frame"), DefaultValue(RibbonWindowFrameAppearance.Standard)]
    [Description("Choose Office2010Aero with Office 2007 Blue, Office 2010 Blue, or a custom theme with an Aero frame palette.")]
    public RibbonWindowFrameAppearance FrameAppearance
    {
        get => _frameAppearance;
        set
        {
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            _ribbon?.VerifyAccess();
            if (_frameAppearance == value) return;
            _ribbon?.SettleMotion();
            _frameAppearance = value;
            PerformLayout();
            RefreshAeroChildClipping();
            Invalidate();
            InvalidateFrameAppearance();
            FrameAppearanceChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Occurs after the requested frame appearance changes.</summary>
    public event EventHandler? FrameAppearanceChanged;

    /// <summary>Gets the current frame presentation. Windows may use a solid backdrop or system border independently of this value.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonWindowFrameAppearance EffectiveFrameAppearance => AeroFrameSettings is not null
        ? FrameAppearance : RibbonWindowFrameAppearance.Standard;

    /// <summary>Gets or sets the tint of the Aero frame when native material is active. Empty follows the explicit TitleBarColor or the palette tint.</summary>
    [Category("Appearance"), DefaultValue(typeof(Color), "")]
    public Color AeroFrameTint
    {
        get => _aeroFrameTint;
        set
        {
            if (!value.IsEmpty && value.A != 255) throw new ArgumentException("Choose an opaque frame tint or reset to Empty.", nameof(value));
            _ribbon?.VerifyAccess();
            if (_aeroFrameTint == value) return;
            bool active = AeroFrameSettings is not null;
            if (active) _ribbon!.SettleMotion();
            _aeroFrameTint = value;
            if (active) InvalidateFrameAppearance();
        }
    }

    /// <summary>Gets or sets tint coverage over active Aero material, from zero to one. Defaults to .16. Solid and inactive fills follow the selected theme.</summary>
    [Category("Appearance"), DefaultValue(.16f)]
    public float AeroFrameTintIntensity
    {
        get => _aeroFrameTintIntensity;
        set
        {
            if (!float.IsFinite(value) || value < 0 || value > 1) throw new ArgumentOutOfRangeException(nameof(value));
            _ribbon?.VerifyAccess();
            if (_aeroFrameTintIntensity == value) return;
            bool active = AeroFrameSettings is not null;
            if (active) _ribbon!.SettleMotion();
            _aeroFrameTintIntensity = value;
            if (active) InvalidateFrameAppearance();
        }
    }

    internal RibbonAeroFrameAppearanceSettings? AeroFrameSettings =>
        FrameAppearance != RibbonWindowFrameAppearance.Standard && _ribbon is { HasWindowCaption: true } ribbon &&
        TopLevel && !DesignMode && LicenseManager.UsageMode != LicenseUsageMode.Designtime && !SystemInformation.HighContrast
        ? ribbon.Theme.AeroFrameAppearance : null;

    private Color AeroTint(RibbonAeroFrameAppearanceSettings frame) => !AeroFrameTint.IsEmpty ? AeroFrameTint
        : !TitleBarColor.IsEmpty ? TitleBarColor
        : _ribbon is { IsTitleBarAccented: true } ribbon ? ribbon.Theme.TitleBarBackground : frame.TintColor;

    private RibbonFill AeroFrameFill(RibbonAeroFrameAppearanceSettings frame, RibbonTheme theme, bool composited)
    {
        if (!composited && frame.SeparateTabBand)
            return CaptionFill(theme, false) ?? new(CaptionColor(theme, false));
        if (!composited || !_captionActive) return frame.InactiveBackground;
        return new(Color.FromArgb((int)Math.Round(255 * AeroFrameTintIntensity), AeroTint(frame)));
    }

    private Color AeroCaptionContrastColor(RibbonAeroFrameAppearanceSettings frame, RibbonTheme theme, bool composited)
    {
        var estimate = composited && _captionActive
            ? RibbonFillColors.Map(frame.ActiveBackground, color => Blend(AeroTint(frame), color, AeroFrameTintIntensity))
            : AeroFrameFill(frame, theme, composited);
        return RibbonFillColors.At(estimate, .5);
    }

    private Color AeroClientBorderColor(bool material) =>
        AeroFrameSettings is { SeparateTabBand: true } && _ribbon is { } ribbon
            ? material ? Color.White : SolidAeroClientBorderColor(ribbon.Theme)
            : Color.Empty;

    private Color SolidAeroClientBorderColor(RibbonTheme theme)
    {
        var titleColor = TitleBarColor;
        if (ReferenceEquals(theme, _solidClientBorderTheme) && titleColor == _solidClientBorderTitleColor)
            return _solidClientBorder;

        var border = RibbonBackstage2007Renderer.WorkspaceBorderColor(theme);
        if (theme.IdentityAccent is { } identity)
        {
            if (!titleColor.IsEmpty)
                border = identity.AdaptFill(new(border), titleColor).Start;
            else if (theme.TitleBarBackgroundFill == identity.CreateCaptionFill(theme.Accent))
                border = identity.AdaptFill(new(border), theme.Accent, identity.CaptionStrength).Start;
        }
        _solidClientBorderTheme = theme;
        _solidClientBorderTitleColor = titleColor;
        return _solidClientBorder = border;
    }

    internal int AeroClientSeparatorY(int joinedHeaderBottom) =>
        joinedHeaderBottom > 0 && _ribbon is { IsBackstageOpen: true } ? joinedHeaderBottom : CaptionHeight - 1;

    internal void PaintAeroClientSeparator(Graphics graphics, Rectangle separator, bool material)
    {
        var color = AeroClientBorderColor(material);
        if (color.A == 0 || separator.Width <= 0) return;
        using var brush = new SolidBrush(color);
        graphics.FillRectangle(brush, separator);
    }

    internal void PaintAeroFrameBand(RibbonPaintContext context, Rectangle band, RibbonAeroFrameAppearanceSettings frame, RibbonFill? fill = null)
    {
        var mode = context.Graphics.CompositingMode;
        try
        {
            // All frame surfaces sample the same canvas. Native material gets
            // one tint application even when restoring under caption feedback.
            if (context.CompositedText) context.Graphics.CompositingMode = CompositingMode.SourceCopy;
            band.Inflate(AeroContentBounds.Left, 0);
            _ribbon!.Painter.PaintFill(context with { BackgroundBounds = band }, fill ?? AeroFrameFill(frame, context.Theme, context.CompositedText));
        }
        finally { context.Graphics.CompositingMode = mode; }
    }

    private void InvalidateFrameAppearance()
    {
        InvalidateCaption();
        if (_ribbon is { HasWindowCaption: true } ribbon)
            ribbon.Invalidate(new Rectangle(0, 0, ribbon.Width, ribbon.BackdropHeaderHeight));
    }

    internal void RefreshAeroFrameLayout()
    {
        if (FrameAppearance == RibbonWindowFrameAppearance.Standard) return;
        PerformLayout();
        RefreshAeroChildClipping();
        Invalidate();
    }

    private void RefreshAeroChildClipping()
    {
        if (!IsHandleCreated || Disposing || _disposingBackdrop || AeroContentBounds == ClientRectangle)
        {
            ReleaseAeroChildClipping();
            return;
        }

        if (_aeroChildClipping is { } clipping) clipping.Refresh();
        else
        {
            var created = _aeroChildClipping = new(this);
            foreach (Control child in Controls) created.Add(child);
        }
    }

    private void ReleaseAeroChildClipping()
    {
        var clipping = _aeroChildClipping;
        _aeroChildClipping = null;
        clipping?.Dispose();
    }

    private void InvalidateAeroEdges()
    {
        var client = ClientRectangle;
        var content = AeroContentBounds;
        if (client == content) return;
        using var edges = new Region(client);
        edges.Exclude(content);
        Invalidate(edges);
    }

    internal void InvalidateBackstageAeroEdges()
    {
        if (AeroFrameSettings is { SeparateTabBand: true } &&
            _ribbon?.TryGetBackstageHeaderJoin(false, out _, out _) == true)
            InvalidateAeroEdges();
    }

    private void PaintAeroEdges(PaintEventArgs e, bool material)
    {
        if (AeroFrameSettings is not { } frame || _ribbon is not { } ribbon) return;
        var client = ClientRectangle;
        var content = AeroContentBounds;
        if (content == client) return;
        var band = new Rectangle(content.Left, 0, content.Width, frame.SeparateTabBand ? CaptionHeight : ribbon.BackdropHeaderHeight);
        RibbonFill? join = null;
        if (!material && frame.SeparateTabBand && ribbon.TryGetBackstageHeaderJoin(false, out var joined, out var canvas))
        {
            join = joined;
            band.Height = canvas.Height;
        }
        var left = Rectangle.FromLTRB(client.Left, client.Top, content.Left, content.Bottom);
        var right = Rectangle.FromLTRB(content.Right, client.Top, client.Right, content.Bottom);
        var bottom = Rectangle.FromLTRB(client.Left, content.Bottom, client.Right, client.Bottom);
        var color = AeroClientBorderColor(material);
        using var borderInk = color.A == 0 ? null : new SolidBrush(color);
        // The gutter strokes start at the same row as the top separator.
        int separatorY = AeroClientSeparatorY(join.HasValue ? band.Bottom : 0);
        int borderHeight = Math.Max(0, content.Bottom - separatorY);
        PaintEdge(left, new(content.Left - 1, separatorY, 1, borderHeight), ref _aeroSideBuffer);
        PaintEdge(right, new(content.Right, separatorY, 1, borderHeight), ref _aeroSideBuffer);
        var rim = Rectangle.Intersect(bottom, new Rectangle(content.Left - 1, content.Bottom, content.Width + 2, 1));
        PaintEdge(bottom, rim, ref _aeroBottomBuffer);

        void PaintEdge(Rectangle edge, Rectangle border, ref RibbonBackdropBuffer? buffer)
        {
            if (edge.Width <= 0 || edge.Height <= 0 || !edge.IntersectsWith(e.ClipRectangle)) return;
            void Paint(Graphics graphics)
            {
                PaintAeroFrameBand(new(graphics, edge, ribbon.Theme, ribbon.Font, DeviceDpi)
                    { CompositedText = material }, band, frame, join);
                if (borderInk is not null && border.Height > 0) graphics.FillRectangle(borderInk, border);
            }
            if (material)
                (buffer ??= new()).Paint(e.Graphics, edge.Size, edge.Height, Color.Transparent, Paint, origin: edge.Location);
            else Paint(e.Graphics);
        }
    }

    private void ReleaseAeroEdgeBuffers()
    {
        _aeroSideBuffer?.Dispose(); _aeroSideBuffer = null;
        _aeroBottomBuffer?.Dispose(); _aeroBottomBuffer = null;
    }

    internal void RefreshAeroBorder(bool force = false)
    {
        const int borderColorAttribute = 34, systemDefault = -1;
        if (!IsHandleCreated || IsDisposed || Disposing || _disposingBackdrop || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        var frame = AeroFrameSettings;
        if (frame is null)
        {
            if (_aeroBorder is not null && DwmSetWindowAttribute(Handle, borderColorAttribute, ref _priorAeroBorder, sizeof(int)) >= 0)
                _aeroBorder = null;
            return;
        }

        var color = HasWindowBackdrop && _captionActive
            ? Blend(AeroTint(frame), frame.ActiveBorderColor, AeroFrameTintIntensity) : frame.InactiveBorderColor;
        int rgb = color.R | color.G << 8 | color.B << 16;
        if (!force && _aeroBorder == rgb) return;
        if (_aeroBorder is null && GetFrameBorderColor(Handle, borderColorAttribute, out _priorAeroBorder, sizeof(int)) < 0)
            _priorAeroBorder = systemDefault;
        if (DwmSetWindowAttribute(Handle, borderColorAttribute, ref rgb, sizeof(int)) >= 0) _aeroBorder = rgb;
    }

    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
    private static extern int GetFrameBorderColor(nint window, int attribute, out int value, int size);
}
