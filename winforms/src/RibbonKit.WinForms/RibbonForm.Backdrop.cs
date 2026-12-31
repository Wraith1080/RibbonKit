using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

public partial class RibbonForm
{
    private const int DwmUseImmersiveDarkMode = 20;
    private RibbonWindowBackdrop _backdrop, _effectiveBackdrop;
    private int _backdropHeight;
    private bool _backdropOwned, _applyingBackdrop, _backdropPaintFailed, _disposingBackdrop;
    private bool _backdropBitmapAlpha;
    private bool _backdropEverShown, _backdropStartupPrepared;
    private bool? _backdropDark;
    private bool? _supportsLayeredChildren;
    private RibbonBackdropBuffer? _captionBackdrop;
    /// <summary>Gets or sets optional native material behind the form and ribbon. Default is None. The material follows the associated ribbon's effective light or dark palette. Host native GDI application controls inside RibbonBackdropPanel to retain opaque text/content. Requires Windows 11 build 22621 or later and layered child window support in the executable's compatibility manifest. Unsupported, high-contrast, layered or borderless windows retain the preference with a solid fallback. Document controls, Opacity, TransparencyKey and the authored ribbon theme are not modified.</summary>
    [Category("Appearance"), DefaultValue(RibbonWindowBackdrop.None)]
    public RibbonWindowBackdrop Backdrop
    {
        get => _backdrop;
        set
        {
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            _ribbon?.VerifyAccess();
            if (_backdrop == value) return;
            _backdrop = value; _backdropPaintFailed = false; RefreshBackdrop(); BackdropChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    /// <summary>Occurs after the requested Backdrop preference changes. Applications can update their own content margins or presentation; the library does not reparent application controls.</summary>
    public event EventHandler? BackdropChanged;
    /// <summary>Gets the native backdrop setting successfully applied to the current handle, or None during fallback or before handle creation. Windows may render an applied material as a solid color according to its transparency, remote-session, power or activation policy.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonWindowBackdrop EffectiveBackdrop => _effectiveBackdrop;
    internal int BackdropHeaderHeight => _ribbon is { HasWindowCaption: true } ribbon
        ? CaptionHeight + RibbonLayoutEngine.Scale(ribbon.LayoutTheme.TabHeight, DeviceDpi) : CaptionHeight;
    internal bool HasWindowBackdrop => _effectiveBackdrop != RibbonWindowBackdrop.None;
    internal bool LayeredChildrenUnavailable => _supportsLayeredChildren == false;
    internal bool UsesBackdropBitmapAlpha => _backdropBitmapAlpha;
    internal static bool CanUseBackdrop(bool supported, bool highContrast, bool customCaption, bool topLevel, double opacity, Color transparencyKey, bool paintFailed)
        => supported && !highContrast && customCaption && topLevel && opacity == 1 && transparencyKey == Color.Empty && !paintFailed;
    private void RefreshBackdrop(bool force = false)
    {
        if (_applyingBackdrop || _disposingBackdrop || !IsHandleCreated || IsDisposed || Disposing) return;
        var previousBackdrop = _effectiveBackdrop;
        _applyingBackdrop = true;
        try
        {
            var requested = CanUseBackdrop(OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621) && LicenseManager.UsageMode != LicenseUsageMode.Designtime && !DesignMode, SystemInformation.HighContrast,
                CustomCaption, TopLevel, Opacity, TransparencyKey, _backdropPaintFailed || RibbonDrawingHold.HasOpacity(Handle)) ? _backdrop : RibbonWindowBackdrop.None;
            if (requested != RibbonWindowBackdrop.None)
            {
                _supportsLayeredChildren ??= RibbonDrawingHold.SupportsLayeredChildren(Handle);
                if (LayeredChildrenUnavailable) requested = RibbonWindowBackdrop.None;
            }
            int height = requested == RibbonWindowBackdrop.None ? 0 : -1;
            if (requested != RibbonWindowBackdrop.None) ApplyBackdropPalette(_ribbon?.Theme.IsDarkPalette == true);
            if (!force && requested == _effectiveBackdrop && height == _backdropHeight) return;
            _ribbon?.SettleMotion();
            if (requested != RibbonWindowBackdrop.None)
            {
                // Windows 11 24H2 exposes premultiplied client alpha directly.
                // Keep WS_CAPTION and the native opening transition instead of
                // turning the whole client into an extended captionless frame.
                int alpha = 1;
                _backdropBitmapAlpha = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 26100)
                    && DwmSetWindowAttribute(Handle, 39, ref alpha, sizeof(int)) >= 0;
                SetMaterialCaptionStyle(!_backdropBitmapAlpha);
                try { _ribbon?.PrepareBackdropEditors(true); }
                catch (Win32Exception error)
                {
                    _backdropPaintFailed = true;
                    ReleaseNativeBackdrop();
                    if (!RecreatingHandle) RefreshBackdropPanels(this);
                    Trace.WriteLine("Native editor backdrop fallback: " + error.Message);
                    return;
                }
                int native = requested == RibbonWindowBackdrop.Mica ? 2 : 3;
                var margins = new BackdropMargins { Left = _backdropBitmapAlpha ? 0 : -1 };
                if (DwmSetWindowAttribute(Handle, 38, ref native, sizeof(int)) >= 0 && DwmExtendFrameIntoClientArea(Handle, ref margins) >= 0)
                { _backdropOwned = true; _effectiveBackdrop = requested; _backdropHeight = height; }
                else { _backdropOwned = true; ReleaseNativeBackdrop(); }
            }
            else ReleaseNativeBackdrop();
            _ribbon?.RefreshBackstage(); // Material and Solid pages use different frame geometry/clips.
            Invalidate(true); _ribbon?.Invalidate(true);
            if (!RecreatingHandle) RefreshBackdropPanels(this);
        }
        finally
        {
            _applyingBackdrop = false;
            RefreshAeroBorder();
            if (previousBackdrop != _effectiveBackdrop && !RecreatingHandle)
                RefreshMdiDocumentCaptions();
        }
    }
    internal void RefreshBackdropPalette()
    {
        if (HasWindowBackdrop && IsHandleCreated) ApplyBackdropPalette(_ribbon?.Theme.IsDarkPalette == true);
    }
    private void ApplyBackdropPalette(bool dark)
    {
        if (_backdropDark == dark) return;
        int enabled = dark ? 1 : 0;
        if (DwmSetWindowAttribute(Handle, DwmUseImmersiveDarkMode, ref enabled, sizeof(int)) >= 0)
            _backdropDark = dark;
    }
    private static void RefreshBackdropPanels(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            RibbonContentMaterialBackground.Refresh(child);
            RibbonContentEditorOpacity.Refresh(child);
            if (child is RibbonBackdropPanel panel && panel.IsHandleCreated && panel.Visible) { panel.EnsureOpaque(); panel.Refresh(); }
            else RefreshBackdropPanels(child);
        }
    }
    /// <inheritdoc />
    protected override void OnShown(EventArgs e)
    {
        PrepareBackdropStartup();
        if (HasWindowBackdrop) _ribbon?.Editors.PaintNativeSurfaces();
        _backdropEverShown = true;
        base.OnShown(e);
    }
    private void PrepareBackdropStartup()
    {
        if (_backdropEverShown || _backdropStartupPrepared || !HasWindowBackdrop || !IsHandleCreated || !IsBackdropWindowVisible(Handle)) return;
        _backdropStartupPrepared = true;
        // Finish native child redirection synchronously in the original show
        // transaction, after Load sizing and before returning to the pump.
        // Do not hide/cloak/re-show the window or consume its DWM animation.
        RefreshBackdropPanels(this); RibbonDrawingHold.Repaint(Handle);
        FlushBackdropDrawing();
    }
    private void ReleaseNativeBackdrop(bool updateFrame = true)
    {
        bool release = _backdropOwned && IsHandleCreated;
        bool repaint = release && updateFrame && !IsDisposed && !Disposing && !_disposingBackdrop && !RecreatingHandle;
        // Stop glass clearing before native calls can reenter painting. Replace
        // the old zero-alpha/black backing while material still covers it, then
        // remove the material and finish the Solid frame/client synchronously.
        _backdropOwned = false; _effectiveBackdrop = RibbonWindowBackdrop.None; _backdropHeight = 0;
        if (repaint) { RibbonDrawingHold.Repaint(Handle); FlushBackdropDrawing(); }
        if (_backdropBitmapAlpha && IsHandleCreated)
        {
            int opaque = 0; DwmSetWindowAttribute(Handle, 39, ref opaque, sizeof(int));
        }
        _backdropBitmapAlpha = false;
        if (release)
        {
            int none = 1; var margins = new BackdropMargins();
            DwmSetWindowAttribute(Handle, 38, ref none, sizeof(int)); DwmExtendFrameIntoClientArea(Handle, ref margins);
        }
        if (_backdropDark == true && IsHandleCreated) ApplyBackdropPalette(false);
        _backdropDark = null;
        SetMaterialCaptionStyle(false, updateFrame);
        _ribbon?.PrepareBackdropEditors(false);
        _captionBackdrop?.Dispose(); _captionBackdrop = null;
        ReleaseAeroEdgeBuffers();
        if (repaint) { RibbonDrawingHold.Repaint(Handle); FlushBackdropDrawing(); }
    }
    internal void BackdropPaintFailed(Exception error)
    {
        Trace.WriteLine("Ribbon backdrop uses solid fallback: " + error.Message);
        _backdropPaintFailed = true; RefreshBackdrop();
    }
    /// <inheritdoc />
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (!HasWindowBackdrop) { base.OnPaintBackground(e); PaintFrameEdges(e, material: false); return; }
        // A zero-alpha black client background exposes the system material.
        nint dc = e.Graphics.GetHdc();
        try { PatBlt(dc, e.ClipRectangle.X, e.ClipRectangle.Y, e.ClipRectangle.Width, e.ClipRectangle.Height, 0x00000042); }
        finally { e.Graphics.ReleaseHdc(dc); }
        try { PaintFrameEdges(e, material: true); }
        catch (Exception error) when (error is Win32Exception or ExternalException)
        {
            BackdropPaintFailed(error);
            base.OnPaintBackground(e);
            PaintFrameEdges(e, material: false);
        }
    }
    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        ReleaseFrameChildClipping();
        // HWND-scoped DWM attributes die with the window. Do not disable them or
        // release/repaint child composition while DWM takes the closing frame.
        // Recreated handles reapply the retained preference in OnHandleCreated.
        _backdropOwned = false; _effectiveBackdrop = RibbonWindowBackdrop.None; _backdropHeight = 0;
        _backdropBitmapAlpha = false; _backdropPaintFailed = false; _backdropDark = null; _supportsLayeredChildren = null;
        _aeroBorder = null;
        SetMaterialCaptionStyle(false, update: false);
        _captionBackdrop?.Dispose(); _captionBackdrop = null;
        ReleaseAeroEdgeBuffers();
        base.OnHandleDestroyed(e);
    }
    [StructLayout(LayoutKind.Sequential)] private struct BackdropMargins { internal int Left, Right, Top, Bottom; }
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
    [DllImport("user32.dll", EntryPoint = "IsWindowVisible")] private static extern bool IsBackdropWindowVisible(nint window);
    [DllImport("dwmapi.dll")] private static extern int DwmExtendFrameIntoClientArea(nint window, ref BackdropMargins margins);
    [DllImport("gdi32.dll")] private static extern bool PatBlt(nint dc, int x, int y, int width, int height, uint operation);
    [DllImport("gdi32.dll", EntryPoint = "GdiFlush")] private static extern bool FlushBackdropDrawing();
}
