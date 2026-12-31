using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace RibbonKit.WinForms;

/// <summary>A native options dialog with a themed navigation rail, application pages and per-page Apply. Attached pages are owned; removed pages are detached without disposal.</summary>
public class RibbonOptionsDialog : Form
{
    private readonly RibbonControl _ribbon;
    private readonly RibbonOptionsListBox _navigation = RibbonLocalization.Bind(new RibbonOptionsListBox() { Name = "OptionsNavigation", DisplayMember = nameof(Text), BorderStyle = BorderStyle.None, DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false, Dock = DockStyle.Fill }, accessibleName: "OptionsPages");
    private readonly Panel _rail = new() { Dock = DockStyle.Left };
    private readonly Panel _viewport = new() { Dock = DockStyle.Fill, AutoScroll = true };
    private readonly Label _heading = new() { AutoSize = true, Dock = DockStyle.Top };
    private readonly RibbonOptionsFooter _footer;
    private readonly OptionsBody _body = new() { Dock = DockStyle.Fill };
    private readonly RoundedPainter _rounded = new();
    private Font? _headingFont;
    private readonly List<Font> _headingFonts = [];
    private bool _accepted, _refreshingPages, _presented;
    private bool _waitingForFirstPaint;
    private bool _loaded, _customCaptionColors;
    private RibbonTheme _appearanceTheme;
    private Cursor? _previousCursor;
    private nint _cloakedStartupWindow;
    private RibbonOptionsPage? _displayedPage;
    private readonly PageCollection _pages;
    internal event Action? ShellPaletteChanged;

    /// <summary>Creates a shell borrowing the ribbon's palette, font and density. Applications add pages containing ordinary native controls.</summary>
    public RibbonOptionsDialog(RibbonControl ribbon)
    {
        ArgumentNullException.ThrowIfNull(ribbon); ribbon.VerifyAccess(); _ribbon = ribbon; _navigation.BindTheme(ribbon, navigation: true); _footer = new(ribbon, legacyDivider: true) { AutoSize = true, Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft }; _pages = new(this);
        AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new(96, 96); Font = ribbon.Font;
        RibbonLocalization.Bind(this, text: "Options"); Name = "RibbonOptionsDialog"; ShowInTaskbar = false; ShowIcon = false;
        MinimizeBox = false; MaximizeBox = false; StartPosition = FormStartPosition.CenterParent;
        _appearanceTheme = ribbon.Theme;
        ApplyShellColors(_appearanceTheme);
        _navigation.SelectedIndexChanged += (_, _) => ShowSelectedPage(); _navigation.DrawItem += DrawNavigation;
        _rail.Controls.Add(_navigation);
        _rail.Paint += (_, e) => RibbonOptionsRenderer.DrawDivider(e.Graphics, _rail.ClientRectangle, ribbon.Theme, DeviceDpi, vertical: true);
        var cancel = RibbonLocalization.Bind(Button("CancelCustomization", "", () => { DialogResult = DialogResult.Cancel; Close(); }), text: "Cancel");
        cancel.CausesValidation = false;
        var ok = RibbonLocalization.Bind(new RibbonOptionsAccentButton(ribbon) { Name = "AcceptCustomization", AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink }, text: "Ok");
        ok.Click += (_, _) => { using var update = new RibbonOptionsListUpdate(this); if (ApplyAll()) { _accepted = true; DialogResult = DialogResult.OK; Close(); } };
        var apply = RibbonLocalization.Bind(Button("ApplyCustomization", "", () => { using var update = new RibbonOptionsListUpdate(this); SelectedPage?.ApplyChanges(); }), text: "Apply");
        _footer.Controls.AddRange([apply, cancel, ok]); CancelButton = cancel; AcceptButton = ok;
        _body.Controls.Add(_viewport); _body.Controls.Add(_heading);
        var middle = new Panel { Dock = DockStyle.Fill }; middle.Controls.Add(_body); middle.Controls.Add(_rail);
        Controls.Add(middle); Controls.Add(_footer);
        RibbonOptionsBackground.Bind(_body, ribbon);
        _viewport.Resize += (_, _) => LayoutPage(); _viewport.Layout += (_, _) => LayoutPage(); UpdateMetrics(false);
        _ribbon.RefreshOptionsAppearance += RefreshAppearance;
        _ribbon.RightToLeftChanged += RefreshDirection;
        RefreshDirection(null, EventArgs.Empty);
    }
    /// <summary>Gets the owned pages. Removing a page detaches it without disposal. A page can belong to only one dialog.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Collection<RibbonOptionsPage> Pages => _pages;
    internal virtual IEnumerable<RibbonOptionsPage> PagesToCancel => _pages;
    /// <summary>Gets or sets the selected page. A non-null selection must belong to Pages.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RibbonOptionsPage? SelectedPage
    {
        get => _navigation.SelectedItem as RibbonOptionsPage;
        set { if (value is not null && !_pages.Contains(value)) throw new ArgumentException("The selected page must belong to this dialog.", nameof(value)); _navigation.SelectedItem = value; }
    }
    private bool ApplyAll()
    {
        foreach (var page in _pages.ToArray()) if (page.CanApply && !page.ValidateDraft()) { SelectedPage = page; return false; }
        foreach (var page in _pages.ToArray()) if (page.CanApply && !page.CommitDraft()) { SelectedPage = page; return false; }
        return true;
    }
    private Button Button(string name, string text, Action action)
    {
        var button = new RibbonOptionsButton(_ribbon) { Name = name, Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, UseVisualStyleBackColor = true };
        button.Click += (_, _) => action(); return button;
    }
    private int ScaleLogical(int value) => (int)Math.Ceiling(value * DeviceDpi / 96d);
    private void ApplyShellColors(RibbonTheme theme)
    {
        BackColor = RibbonOptionsRenderer.Background(theme);
        ForeColor = theme.Foreground;
        _rail.BackColor = _navigation.BackColor = RibbonOptionsRenderer.NavigationBackground(theme);
    }
    private void RefreshAppearance()
    {
        if (Disposing || IsDisposed) return;
        var theme = _ribbon.Theme;
        if (!ReferenceEquals(_appearanceTheme, theme))
        {
            _appearanceTheme = theme;
            ApplyShellColors(theme);
            RibbonOptionsBackground.Bind(_body, _ribbon);
            if (IsHandleCreated) _customCaptionColors = ApplyCaptionColors(this, theme, _customCaptionColors);
            UpdateMetrics(false);
            ShellPaletteChanged?.Invoke();
            Invalidate(true);
        }
        if (_loaded) _ribbon.NotifyContentAppearance(this, RibbonContentSurface.OptionsDialog);
        foreach (var page in _pages.ToArray())
            if (ReferenceEquals(page.Parent, _viewport)) _ribbon.NotifyContentAppearance(page, RibbonContentSurface.OptionsPage);
    }
    internal static void BindCaptionColors(Form dialog, RibbonControl ribbon)
    {
        dialog.HandleCreated += (_, _) => ApplyCaptionColors(dialog, ribbon.Theme);
    }
    private static bool ApplyCaptionColors(Form dialog, RibbonTheme theme, bool resetPrevious = false)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return false;
        var background = theme.OptionsAppearance?.CaptionBackgroundColor ?? Color.Empty;
        bool custom = !background.IsEmpty && !SystemInformation.HighContrast;
        if (!custom && !resetPrevious) return false;
        int caption = custom ? ColorTranslator.ToWin32(background) : -1; // DWMWA_COLOR_DEFAULT
        int text = custom ? ColorTranslator.ToWin32(theme.OptionsAppearance is { CaptionForeground.IsEmpty: false } options
            ? options.CaptionForeground : theme.Foreground) : -1;
        if (DwmSetWindowAttribute(dialog.Handle, 35, ref caption, sizeof(int)) < 0) return false; // DWMWA_CAPTION_COLOR
        DwmSetWindowAttribute(dialog.Handle, 36, ref text, sizeof(int)); // DWMWA_TEXT_COLOR
        return custom;
    }
    private void RefreshPages(RibbonOptionsPage? preferred = null)
    {
        var selected = preferred ?? SelectedPage; _refreshingPages = true;
        _navigation.BeginUpdate(); _navigation.Items.Clear(); foreach (var page in _pages) _navigation.Items.Add(page);
        _navigation.SelectedItem = selected is not null && _pages.Contains(selected) ? selected : _pages.FirstOrDefault();
        _navigation.EndUpdate(); _refreshingPages = false; ShowSelectedPage();
    }
    private void PageTextChanged(object? sender, EventArgs e)
    {
        MeasureNavigation();
        if (ReferenceEquals(sender, SelectedPage)) _heading.Text = SelectedPage?.Text;
        _navigation.Invalidate();
    }

    private void MeasureNavigation()
    {
        int minimum = Math.Max(ScaleLogical(184), Font.Height * 11);
        int desired = _pages.Select(page => TextRenderer.MeasureText(page.Text, Font).Width + ScaleLogical(36)).DefaultIfEmpty(minimum).Max();
        _rail.Width = Math.Clamp(desired, minimum, Math.Max(minimum, ScaleLogical(270)));
    }
    private void ShowSelectedPage()
    {
        if (_refreshingPages) return;
        var selected = SelectedPage;
        if (_presented && Visible && !ReferenceEquals(selected, _displayedPage))
            _body.EnablePageCompositing();
        _body.SuspendLayout();
        _viewport.SuspendLayout();
        try
        {
            _heading.Text = selected?.Text ?? "";
            _viewport.AutoScrollPosition = Point.Empty;
            _viewport.AutoScrollMinSize = selected?.MinimumSize ?? Size.Empty;
        }
        finally
        {
            _viewport.ResumeLayout(true);
            _body.ResumeLayout(true);
        }
        LayoutPage();
        foreach (var page in _pages)
            if (!ReferenceEquals(page, SelectedPage)) page.Hide();
        SelectedPage?.Show();
        _displayedPage = SelectedPage;
        RefreshApplyAction();
    }
    internal void RefreshApplyAction() => _footer.Controls["ApplyCustomization"]!.Enabled = SelectedPage?.CanApply == true;
    private void LayoutPage()
    {
        if (SelectedPage is not { } page) return;
        var minimum = page.MinimumSize; _viewport.AutoScrollMinSize = minimum;
        page.Bounds = new(_viewport.AutoScrollPosition.X, _viewport.AutoScrollPosition.Y, Math.Max(minimum.Width, _viewport.ClientSize.Width), Math.Max(minimum.Height, _viewport.ClientSize.Height));
    }
    private void UpdateMetrics(bool initial)
    {
        if (_ribbon is null || _pages is null || Disposing || IsDisposed) return;
        SuspendLayout(); int gap = ScaleLogical(8);
        MeasureNavigation(); _rail.Padding = new(gap, ScaleLogical(14), gap, gap);
        _body.Padding = new(ScaleLogical(22), ScaleLogical(16), ScaleLogical(16), gap);
        _navigation.ItemHeight = RibbonQuickAccessEditorMetrics.ButtonHeight(DeviceDpi, Font.Height, _ribbon.Density) + ScaleLogical(8);
        // WinForms can still measure a previous heading font during a parent
        // DPI autoscale pass. Retain these owned fonts until child disposal.
        var shell = new Layout.RibbonOptionsShellMetrics(_ribbon.Theme, DeviceDpi);
        _headingFont = new(Font.FontFamily, shell.HeadingPoints(Font), shell.HeadingStyle(Font)); _headingFonts.Add(_headingFont);
        _heading.Font = _headingFont; _heading.Padding = new(0, 0, 0, shell.HeadingPadding);
        _footer.Padding = new(gap);
        foreach (var button in _footer.Controls.Cast<Button>())
        { button.MinimumSize = new(ScaleLogical(88), RibbonQuickAccessEditorMetrics.ButtonHeight(DeviceDpi, Font.Height, _ribbon.Density)); button.Margin = new(gap / 2); }
        var work = Screen.FromControl(this).WorkingArea;
        var available = new Size(Math.Max(1, work.Width - ScaleLogical(16)), Math.Max(1, work.Height - ScaleLogical(16)));
        bool touch = _ribbon.Density == RibbonDensity.Touch;
        MinimumSize = new(Math.Min(ScaleLogical(760), available.Width), Math.Min(ScaleLogical(touch ? 470 : 390), available.Height));
        if (initial) Size = new(Math.Min(ScaleLogical(touch ? 1030 : 920), available.Width), Math.Min(ScaleLogical(touch ? 650 : 520), available.Height));
        if (Width > available.Width || Height > available.Height) Size = new(Math.Min(Width, available.Width), Math.Min(Height, available.Height));
        ResumeLayout(true); LayoutPage(); _navigation.Invalidate();
    }
    private void RefreshDirection(object? sender, EventArgs e)
    {
        _rail.Dock = _ribbon.IsRtl ? DockStyle.Right : DockStyle.Left;
        _footer.FlowDirection = _ribbon.IsRtl ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
        _heading.RightToLeft = _ribbon.IsRtl ? RightToLeft.Yes : RightToLeft.No;
        _navigation.Invalidate();
        PerformLayout();
    }

    private void DrawNavigation(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || _navigation.Items[e.Index] is not RibbonOptionsPage page) return;
        RibbonOptionsRenderer.DrawNavigation(_ribbon.Painter, _rounded,
            new(e.Graphics, e.Bounds, _ribbon.Theme, Font, DeviceDpi) { Density = _ribbon.Density, RightToLeft = _ribbon.IsRtl, Hot = _navigation.HotIndex == e.Index }, page.Text,
            e.State.HasFlag(DrawItemState.Selected), _navigation.Focused);
    }
    /// <inheritdoc />
    protected override void SetVisibleCore(bool value)
    {
        if (value && !_presented && !_waitingForFirstPaint)
        {
            _previousCursor = Cursor.Current;
            _waitingForFirstPaint = true;
            Cursor.Current = Cursors.WaitCursor;
            if (IsHandleCreated) CloakStartupWindow();
        }
        try { base.SetVisibleCore(value); }
        catch { FinishStartup(); throw; }
        if (!Visible) FinishStartup();
    }
    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        if (_waitingForFirstPaint) CloakStartupWindow();
        base.OnHandleCreated(e);
        _customCaptionColors = ApplyCaptionColors(this, _ribbon.Theme);
    }
    /// <inheritdoc />
    protected override void OnHandleDestroyed(EventArgs e)
    {
        _cloakedStartupWindow = 0;
        base.OnHandleDestroyed(e);
    }
    /// <inheritdoc />
    protected override void WndProc(ref Message m)
    {
        // Keep the wait cursor when Windows rechecks it over the client area
        // during startup. Native controls retain their own cursor properties.
        if (_waitingForFirstPaint && m.Msg == 0x20 && (short)m.LParam == 1) // WM_SETCURSOR / HTCLIENT
        {
            Cursor.Current = Cursors.WaitCursor;
            m.Result = 1;
            return;
        }
        base.WndProc(ref m);
    }
    /// <inheritdoc />
    protected override void OnLoad(EventArgs e)
    {
        try
        {
            _loaded = true;
            RefreshAppearance();
            base.OnLoad(e);
            UpdateMetrics(true);
            RefreshPages();
            // Measure first, then place the final rectangle while the window
            // is still in its startup path rather than moving it from Shown.
            if (StartPosition == FormStartPosition.CenterParent) CenterToParent();
            FitWorkingArea();
        }
        catch { FinishStartup(); throw; }
    }
    /// <inheritdoc />
    protected override void OnShown(EventArgs e)
    {
        try
        {
            // Finish pending client paints before handing the completed UI to callers.
            if (IsHandleCreated && Visible)
            {
                if (_cloakedStartupWindow != 0) RibbonDrawingHold.Repaint(Handle);
                else RibbonDrawingHold.UpdatePending(Handle);
            }
            _presented = true;
        }
        finally { FinishStartup(); }
        base.OnShown(e);
    }
    private void CloakStartupWindow()
    {
        if (!TopLevel || DesignMode || LicenseManager.UsageMode == LicenseUsageMode.Designtime || !OperatingSystem.IsWindowsVersionAtLeast(6, 2)) return;
        var appearance = _ribbon.Theme.OptionsAppearance;
        if (appearance?.BackgroundFill is not { } body || RibbonFillColors.IsSolid(body)) return;
        if (DwmGetWindowAttribute(Handle, 14, out int cloak, sizeof(int)) < 0 || (cloak & 1) != 0) return; // DWMWA_CLOAKED / DWM_CLOAKED_APP
        int hide = 1;
        // DWM still composes the HWND while cloaked. The normal dialog style,
        // owner, input and layout can be ready before its first visible frame.
        if (DwmSetWindowAttribute(Handle, 13, ref hide, sizeof(int)) >= 0) _cloakedStartupWindow = Handle; // DWMWA_CLOAK
    }
    private void FinishStartup()
    {
        if (_cloakedStartupWindow != 0)
        {
            nint window = _cloakedStartupWindow;
            _cloakedStartupWindow = 0;
            int show = 0;
            DwmSetWindowAttribute(window, 13, ref show, sizeof(int));
        }
        RestoreStartupCursor();
    }
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);
    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(nint window, int attribute, out int value, int size);
    private void RestoreStartupCursor()
    {
        if (!_waitingForFirstPaint) return;
        _waitingForFirstPaint = false;
        if (Cursor.Current?.Handle == Cursors.WaitCursor.Handle) Cursor.Current = _previousCursor;
        _previousCursor = null;
    }
    private void FitWorkingArea()
    {
        if (!IsDisposed && !Disposing) Bounds = RibbonQuickAccessEditorMetrics.ClampWindow(Bounds, Screen.FromControl(this).WorkingArea, DeviceDpi);
    }
    /// <inheritdoc />
    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e); UpdateMetrics(false);
        // Run once more after WinForms installs the new monitor's suggested
        // bounds and scales child controls. Use that monitor's working area.
        if (IsHandleCreated) BeginInvoke(() => { UpdateMetrics(false); FitWorkingArea(); });
    }
    /// <inheritdoc />
    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); UpdateMetrics(false); }
    /// <inheritdoc />
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel) { _accepted = false; return; }
        if (!_accepted) foreach (var page in PagesToCancel.ToArray()) page.CancelDraft();
    }
    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ribbon.RightToLeftChanged -= RefreshDirection;
            _ribbon.RefreshOptionsAppearance -= RefreshAppearance;
            _ribbon.ForgetContentAppearance(this);
            RestoreStartupCursor();
            foreach (var page in _pages)
            {
                page.TextChanged -= PageTextChanged;
                _ribbon.ForgetContentAppearance(page);
            }
        }
        base.Dispose(disposing);
        if (disposing) { foreach (var font in _headingFonts) font.Dispose(); _headingFonts.Clear(); _headingFont = null; _rounded.Dispose(); }
    }
    private sealed class OptionsBody : Panel
    {
        private bool _composePages;
        internal void EnablePageCompositing()
        {
            if (_composePages) return;
            _composePages = true;
            UpdateStyles();
        }
        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                // Buffer visible page switches across the native child HWNDs.
                // The initial dialog layout uses the normal WinForms paint path.
                if (_composePages) parameters.ExStyle |= 0x02000000; // WS_EX_COMPOSITED
                return parameters;
            }
        }
    }
    private sealed class PageCollection(RibbonOptionsDialog owner) : Collection<RibbonOptionsPage>
    {
        protected override void InsertItem(int index, RibbonOptionsPage item)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (item.IsDisposed || item.Parent is not null || Contains(item)) throw new InvalidOperationException("Options pages must be live, unattached controls.");
            var selected = owner.SelectedPage; base.InsertItem(index, item);
            item.Visible = false; owner._viewport.Controls.Add(item); item.TextChanged += owner.PageTextChanged; owner.RefreshPages(selected);
            owner._ribbon.NotifyContentAppearance(item, RibbonContentSurface.OptionsPage);
        }
        protected override void RemoveItem(int index)
        {
            var item = this[index]; item.TextChanged -= owner.PageTextChanged; owner._viewport.Controls.Remove(item);
            base.RemoveItem(index); owner._ribbon.ForgetContentAppearance(item); owner.RefreshPages();
        }
        protected override void ClearItems() { while (Count > 0) RemoveAt(Count - 1); }
        protected override void SetItem(int index, RibbonOptionsPage item)
        {
            ArgumentNullException.ThrowIfNull(item); if (ReferenceEquals(item, this[index])) return;
            if (item.IsDisposed || item.Parent is not null || Contains(item)) throw new InvalidOperationException("Options pages must be live, unattached controls.");
            RemoveItem(index); InsertItem(index, item);
        }
    }
}
