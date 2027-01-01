using System.ComponentModel;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// One native editor per model. Popup windows borrow its presentation, never own it.
internal sealed partial class RibbonEditorManager(RibbonControl ribbon) : IDisposable
{
    internal void SetBackdrop(bool enabled) { foreach (var presenter in _editors.Values) presenter.SetBackdrop(enabled); }
    internal void PaintNativeSurfaces()
    {
        foreach (var presenter in _editors.Values)
            if (presenter.Visible && presenter.IsHandleCreated) presenter.PaintNativeSurface();
    }
    internal void RepaintMovedBackdropEditors()
    {
        foreach (var presenter in _editors.Values)
            presenter.RepaintMovedBackdropEditor();
    }
    internal void SetBackdropOpacity(byte alpha) { foreach (var presenter in _editors.Values) presenter.SetBackdropOpacity(alpha); }
    private readonly Dictionary<RibbonItem, Presenter> _editors = [];
    private System.Windows.Forms.Timer? _preloadTimer;
    private bool _painted;
    private bool _syncing, _disposed;
    internal void NotifyPainted()
    {
        if (_painted) return;
        _painted = true;
        if (ribbon.RetainedElements.OfType<RibbonItem>().Any(NeedsPreload)) SchedulePreload();
    }
    internal void PausePreload()
    {
        _painted = false;
        _preloadTimer?.Stop();
    }
    internal void SchedulePreload()
    {
        if (!_painted || _disposed || ribbon.IsInDesignMode) return;
        if (_preloadTimer is null)
        {
            _preloadTimer = new() { Interval = 32 };
            _preloadTimer.Tick += PreloadTick;
        }
        _preloadTimer.Start();
    }
    private bool NeedsPreload(RibbonItem item) =>
        item is IRibbonEditorItem { PreloadEditor: true } && !item.IsDisposed && !_editors.ContainsKey(item);
    private void PreloadTick(object? sender, EventArgs e)
    {
        if (!ribbon.CanPreloadEditors || _syncing) return;
        if (!PreloadNext()) _preloadTimer!.Stop();
    }
    internal bool PreloadNext()
    {
        if (ribbon.RetainedElements.OfType<RibbonItem>().FirstOrDefault(NeedsPreload) is not { } item) return false;
        _syncing = true;
        try
        {
            var presenter = new Presenter(ribbon, item);
            _editors.Add(item, presenter);
            try { presenter.Preload(); }
            catch { _editors.Remove(item); presenter.Dispose(); throw; }
            return true;
        }
        finally { _syncing = false; }
    }
    internal bool HasOpenList => _editors.Values.Any(p => p.ListOpen);
    internal bool ContainsFocus => _editors.Values.Any(p => p.Editor.ContainsFocus || p.ListOpen);
    internal Action? ParkInlineHandlesForDirectionChange()
    {
        Action? restoreFocus = null;
        foreach (var presenter in _editors.Values.ToArray())
        {
            if (!presenter.IsHandleCreated || !ReferenceEquals(presenter.Parent, ribbon)) continue;
            if (presenter.Editor.ContainsFocus) restoreFocus = () => presenter.FocusEditor();
            // Keep the native EDIT and ComboBox together if WinForms rebuilds
            // the ribbon HWND. A reflected child can otherwise be recreated.
            presenter.Parent = null;
        }
        return restoreFocus;
    }
    internal TextBox? EditorFor(RibbonTextBoxItem item) => _editors.GetValueOrDefault(item)?.Editor as TextBox;
    internal ComboBox? EditorFor(RibbonComboBoxItem item) => _editors.GetValueOrDefault(item)?.Editor as ComboBox;
    internal bool CommitFocused() => _editors.Values.FirstOrDefault(p => p.Editor.ContainsFocus || p.ListOpen)?.CommitAndCloseList() ?? true;
    internal bool PaintMotionScene(Control child, Graphics graphics)
    {
        if (_editors.Values.FirstOrDefault(p => ReferenceEquals(p, child)) is not { } presenter) return false;
        presenter.PaintMotionScene(graphics); return true;
    }
    internal bool IsDropDownOpen(RibbonComboBoxItem item) => _editors.GetValueOrDefault(item) is { ListOpen: true, QuickReference: null };
    internal bool IsQuickAccessOpen(RibbonQuickAccessComboBoxReference reference) => _editors.Values.Any(p => p.ListOpen && ReferenceEquals(p.QuickReference, reference));
    internal void CloseQuickAccess(RibbonQuickAccessComboBoxReference reference)
    {
        foreach (var presenter in _editors.Values.Where(p => ReferenceEquals(p.QuickReference, reference)).ToArray()) presenter.SetDropDown(false);
    }
    internal void OpenQuickAccess(RibbonQuickAccessComboBoxReference reference, Control opener, Rectangle anchor)
    {
        if (_disposed || ribbon.IsInDesignMode || ribbon.IsBackstageOpen || !RibbonQuickAccess.Available(reference) || reference.Source is not { } source) return;
        CloseLists();
        ribbon.Popups.PrepareChoice(opener);
        if (!RibbonQuickAccess.Available(reference) || !ReferenceEquals(reference.Source, source) || opener.IsDisposed || !opener.Visible) return;
        var targets = opener is RibbonPopupSurface popup ? popup.Targets : ribbon.Snapshot.Targets;
        if (targets.FirstOrDefault(t => ReferenceEquals(t.Element, reference)) is not { } target || target.VisibleBounds.IsEmpty) return;
        anchor = target.VisibleBounds;
        if (!_editors.TryGetValue(source, out var presenter)) _editors[source] = presenter = new(ribbon, source);
        presenter.OpenProjected(reference, opener, anchor);
    }
    internal void OpenCompact(RibbonComboBoxItem item, Control opener, Rectangle anchor)
    {
        if (_disposed || ribbon.IsInDesignMode || ribbon.IsBackstageOpen || !item.EffectiveEnabled || !item.Visible) return;
        CloseLists(); ribbon.Popups.PrepareChoice(opener);
        if (opener.IsDisposed || !opener.Visible || !item.EffectiveEnabled || !item.Visible) return;
        var targets = opener is RibbonPopupSurface popup ? popup.Targets : ribbon.Snapshot.Targets;
        if (targets.FirstOrDefault(t => ReferenceEquals(t.Element, item) && t.Size == RibbonItemSize.Small) is not { Enabled: true } target || target.VisibleBounds.IsEmpty) return;
        if (!_editors.TryGetValue(item, out var presenter)) _editors[item] = presenter = new(ribbon, item);
        presenter.OpenProjected(null, opener, target.VisibleBounds);
    }
    internal void SetDropDown(RibbonComboBoxItem item, bool open)
    {
        if (open && ribbon.IsBackstageOpen) return;
        if (open)
        {
            var popup = ribbon.Popups.Surfaces.LastOrDefault(surface => surface.Targets.Any(t => ReferenceEquals(t.Element, item) && t.Size == RibbonItemSize.Small));
            Control opener = popup ?? (Control)ribbon;
            var targets = popup?.Targets ?? ribbon.Snapshot.Targets;
            if (targets.FirstOrDefault(t => ReferenceEquals(t.Element, item) && t.Size == RibbonItemSize.Small) is { } target)
            {
                if (!IsDropDownOpen(item)) OpenCompact(item, opener, target.VisibleBounds);
                return;
            }
        }
        if (_editors.TryGetValue(item, out var presenter)) presenter.SetDropDown(open);
    }
    internal bool ProcessListKey(Keys keys) => _editors.Values.FirstOrDefault(p => p.ListOpen)?.ProcessListKey(keys) ?? false;
    internal bool ContainsListPoint(Point point) => _editors.Values.Any(p => p.Choice?.ContainsPoint(point) == true);
    internal bool OwnsWindow(nint handle) => _editors.Values.Any(p => p.Choice?.OwnsWindow(handle) == true);
    internal void CloseLists(RibbonItem? except = null)
    {
        foreach (var entry in _editors.Where(p => !ReferenceEquals(p.Key, except)).ToArray()) entry.Value.SetDropDown(false);
    }
    internal void OutsidePress(Point point)
    {
        foreach (var presenter in _editors.Values.ToArray())
            if (presenter.ListOpen && !presenter.ScreenField.Contains(point)) presenter.SetDropDown(false);
    }
    internal bool ProcessListCharacter(char value)
    {
        var presenter = _editors.Values.FirstOrDefault(p => p.ListOpen);
        return presenter?.ProcessCharacter(value) ?? false;
    }
    internal void Sync()
    {
        if (_syncing || _disposed || ribbon.IsInDesignMode) return;
        _syncing = true;
        try
        {
            var owned = ribbon.RetainedElements.OfType<RibbonItem>().Where(i => !i.IsDisposed && i is IRibbonEditorItem).ToHashSet();
            foreach (var item in _editors.Keys.Where(i => !owned.Contains(i)).ToArray())
            {
                _editors[item].Dispose();
                _editors.Remove(item);
            }
            var slots = new Dictionary<RibbonItem, (Control Surface, RibbonTarget Target)>();
            void Add(Control surface, IEnumerable<RibbonTarget> targets)
            {
                foreach (var target in targets)
                    if (target.Element is RibbonItem item && RibbonEditorLayout.IsField(item, target.Size) && !target.VisibleBounds.IsEmpty)
                        slots[item] = (surface, target);
            }
            Add(ribbon, ribbon.Snapshot.Targets);
            foreach (var popup in ribbon.Popups.Surfaces) Add(popup, popup.Targets);
            foreach (var item in owned)
            {
                bool shown = slots.TryGetValue(item, out var slot);
                if (!_editors.TryGetValue(item, out var presenter))
                {
                    if (!shown)
                    {
                        if (item is IRibbonEditorItem { PreloadEditor: true }) SchedulePreload();
                        continue;
                    }
                    _editors[item] = presenter = new(ribbon, item);
                }
                if (shown) presenter.Present(slot.Surface, slot.Target);
                else presenter.Park();
            }
        }
        finally { _syncing = false; }
    }
    internal bool Focus(RibbonItem item)
    {
        if (ribbon.IsBackstageOpen) return false;
        Sync();
        return _editors.TryGetValue(item, out var presenter) && presenter.FocusEditor();
    }
    internal void Release(Control surface)
    {
        foreach (var presenter in _editors.Values.ToArray()) presenter.Release(surface);
    }
    public void Dispose()
    {
        _disposed = true;
        CloseTextMenu();
        _preloadTimer?.Dispose();
        foreach (var presenter in _editors.Values.ToArray()) presenter.Dispose();
        _editors.Clear();
    }

    private sealed partial class Presenter : Control
    {
        private RibbonDrawingHold? _backdropOpacity;
        private bool _backdrop, _settingBackdrop, _backdropSurfaceReady;
        private bool _backdropEditorMoved;
        private bool _comboHot;
        private byte _backdropAlpha = 255;
        private Presentation? _presentation;
        private sealed record Presentation(Control Surface, Rectangle Bounds, int LabelWidth, Rectangle Clip,
            RibbonTheme Theme, RibbonRenderer Renderer, Font Font, RibbonDensity Density, int Dpi, string Label, object Value,
            int ChoicesVersion, bool Editable, bool ReadOnly, bool FillMenuWidth, bool Enabled, bool Material, RibbonLayoutMode Layout, bool Rtl);
        internal void SetBackdrop(bool enabled)
        {
            _backdrop = enabled;
            if (_settingBackdrop) return;
            _settingBackdrop = true;
            try
            {
                // Opaque popups do not share the extended host frame. Release
                // our material composition when a retained editor moves there,
                // and re-establish it before returning to the live ribbon.
                bool apply = enabled && IsHandleCreated && _ribbon.FindForm() is { IsHandleCreated: true } form && NativeRoot(Handle) == form.Handle;
                if (!apply) { _backdropOpacity?.Dispose(); _backdropOpacity = null; _backdropSurfaceReady = false; SetStyle(ControlStyles.OptimizedDoubleBuffer, true); return; }
                if (_backdropOpacity is null && !RibbonDrawingHold.HasOpacity(Handle))
                {
                    // A newly redirected native subtree has a black backing
                    // until both the presenter and EDIT/ComboBox have painted.
                    // Retain hit testing while that first backing is prepared.
                    _backdropSurfaceReady = false;
                    _backdropAlpha = 1;
                    _backdropOpacity = RibbonDrawingHold.Create(Handle, _backdropAlpha, compositeChildren: true);
                }
                // Publish a ComboBox's background, frame and arrow together.
                // InvalidateFrame excludes the native text from that buffer's
                // updates; the child keeps its own already-painted selection.
                SetStyle(ControlStyles.OptimizedDoubleBuffer, _backdropOpacity is null || _editor is ComboBox);
                if (!_backdropSurfaceReady && _editor.IsHandleCreated && IsWindowVisible(Handle) && IsWindowVisible(_editor.Handle))
                    PaintNativeSurface();
                SetBackdropOpacity(_ribbon.BackdropBodyMasked ? (byte)1 : (byte)255);
            }
            finally { _settingBackdrop = false; }
        }
        internal void SetBackdropOpacity(byte alpha)
        {
            if (!_backdropSurfaceReady) alpha = 1;
            if (_backdropOpacity is null || _backdropAlpha == alpha) return;
            _backdropOpacity.SetOpacity(alpha); _backdropAlpha = alpha;
        }
        internal void PaintNativeSurface()
        {
            // Layered child HWNDs have separate redirection. Warm them directly
            // once native parenting/show has completed, outside OnPaint.
            RibbonDrawingHold.Repaint(Handle);
            if (_editor.IsHandleCreated && _editor.Visible) RibbonDrawingHold.Repaint(_editor.Handle);
            if (_backdropOpacity is not null && _editor.IsHandleCreated && IsWindowVisible(Handle) && IsWindowVisible(_editor.Handle))
            {
                FlushNativeDrawing(); _backdropSurfaceReady = true;
                SetBackdropOpacity(_ribbon.BackdropBodyMasked ? (byte)1 : (byte)255);
            }
        }
        internal void RepaintMovedBackdropEditor()
        {
            if (!_backdropEditorMoved) return;
            _backdropEditorMoved = false;
            if (_backdropOpacity is not null && Visible && IsHandleCreated) PaintNativeSurface();
        }
        protected override void OnHandleCreated(EventArgs e) { _presentation = null; base.OnHandleCreated(e); SetBackdrop(_backdrop || _ribbon.HasWindowBackdrop); }
        protected override void OnHandleDestroyed(EventArgs e) { _presentation = null; _backdropOpacity?.Dispose(); _backdropOpacity = null; _backdropSurfaceReady = false; base.OnHandleDestroyed(e); }
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg is 0x18 or 0x47) SetBackdrop(_backdrop || _ribbon.HasWindowBackdrop);
        }
        private static nint NativeRoot(nint window) => GetAncestor(window, 2);
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern nint GetAncestor(nint window, uint flags);
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
        [System.Runtime.InteropServices.DllImport("gdi32.dll", EntryPoint = "GdiFlush")] private static extern bool FlushNativeDrawing();
        private readonly RibbonControl _ribbon;
        private readonly RibbonItem _item;
        private readonly IRibbonEditorItem _value;
        private readonly Control _editor;
        private object _accepted, _lastModel;
        private object? _listStart;
        private bool _applying, _ending, _editing, _dirty, _changingValue;
        private int _labelWidth, _choicesVersion = -1;
        private Rectangle _clip, _field;
        private bool _comboPressed;
        private bool SimplifiedInline => _ribbon.LayoutMode == RibbonLayoutMode.Simplified && (ReferenceEquals(Parent, _ribbon) || Parent is RibbonPopupSurface { OwnerElement: RibbonTab });
        internal RibbonQuickAccessComboBoxReference? QuickReference { get; private set; }
        private Control? _quickOpener;
        private Rectangle _quickAnchor;
        private int _listChoicesVersion;
        private Region? _ownedRegion;
        internal Control Editor => _editor;
        internal void PaintMotionScene(Graphics graphics)
        {
            // DrawToBitmap ignores a native ComboBox's text-only HWND region and
            // prints its square native arrow over our themed frame. Paint the
            // presenter normally, then copy only the live editor's visible region.
            using var presentation = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            RibbonMotionScene.PrintClient(this, presentation);
            using (var local = Graphics.FromImage(presentation))
            {
                if (_editor.Visible && _editor.Width > 0 && _editor.Height > 0)
                {
                    using var image = new Bitmap(_editor.Width, _editor.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
                    _editor.DrawToBitmap(image, new(Point.Empty, image.Size));
                    local.TranslateTransform(_editor.Left, _editor.Top);
                    if (_editor.Region is { } region) local.SetClip(region, System.Drawing.Drawing2D.CombineMode.Intersect);
                    local.DrawImageUnscaled(image, Point.Empty);
                }
            }
            var state = graphics.Save();
            try { var clip = _clip; clip.Offset(Left, Top); graphics.SetClip(clip, System.Drawing.Drawing2D.CombineMode.Intersect); graphics.DrawImageUnscaled(presentation, Location); }
            finally { graphics.Restore(state); }
        }
        internal RibbonChoicePopup? Choice { get; private set; }
        internal bool ListOpen => Choice?.Visible ?? false;
        internal Rectangle ScreenField => _quickOpener is { IsDisposed: false } opener ? opener.RectangleToScreen(_quickAnchor) : RectangleToScreen(_field);
        internal bool ProcessCharacter(char value)
        {
            if ((_item is not RibbonComboBoxItem { IsEditable: false } && _quickOpener is null) || !ListOpen) return false;
            Choice!.Character(value); return true;
        }
        internal Presenter(RibbonControl ribbon, RibbonItem item)
        {
            _ribbon = ribbon; _item = item; _value = (IRibbonEditorItem)ribbon.CommandCatalog.Structure.Source(item); _accepted = _lastModel = _value.CaptureEdit();
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            TabStop = false;
            RightToLeft = RightToLeft.No; // The editor's direction is applied without mirroring this presenter HWND.
            if (item is RibbonComboBoxItem)
            {
                // The renderer owns the frame/arrow. Native Flat drawing adds
                // hover erases even though its border is outside our text clip.
                var combo = new NativeComboBox(this) { TabStop = false, Name = item.Id, FlatStyle = FlatStyle.Standard, IntegralHeight = false, DrawMode = DrawMode.OwnerDrawVariable };
                _editor = combo;
                combo.SelectedIndexChanged += (_, _) => ReadNativeValue(true);
                combo.SelectionChangeCommitted += (_, _) =>
                {
                    if (_applying || IsDisposed) return;
                    ReadNativeValue(true);
                    if (IsDisposed) return;
                    if (!TryCommit()) RestoreList();
                };
            }
            else _editor = new NativeTextBox(this) { BorderStyle = BorderStyle.None, AutoSize = false, TabStop = false, Name = item.Id };
            Controls.Add(_editor);
            _editor.TextChanged += (_, _) => ReadNativeValue();
        }
        internal void Preload()
        {
            _applying = true;
            try
            {
                Visible = false;
                Parent = _ribbon;
                Font = _ribbon.Font;
                if (_editor is ComboBox native && _item is RibbonComboBoxItem choice) PrepareChoices(native, choice);
                // Create the real handles while parked. Present applies the current
                // slot, palette and value when the editor actually becomes visible.
                _ = Handle;
                _ = _editor.Handle;
            }
            finally { _applying = false; }
        }
        private void PrepareChoices(ComboBox native, RibbonComboBoxItem choice)
        {
            var style = choice.IsEditable ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList;
            if (_choicesVersion == choice.ChoicesVersion && native.DropDownStyle == style) return;
            CloseChoice(false);
            native.DropDownStyle = style;
            if (_choicesVersion == choice.ChoicesVersion) return;
            native.BeginUpdate();
            try { native.Items.Clear(); native.Items.AddRange(choice.Items.Cast<object>().ToArray()); }
            finally { native.EndUpdate(); }
            _choicesVersion = choice.ChoicesVersion;
        }
        private (int Start, int Length) Selection => _editor switch
        {
            TextBox text => (text.SelectionStart, text.SelectionLength),
            ComboBox combo when ((RibbonComboBoxItem)_item).IsEditable => (combo.SelectionStart, combo.SelectionLength),
            _ => (0, 0)
        };
        private void SelectText(int start, int length)
        {
            start = Math.Min(start, _editor.Text.Length);
            length = Math.Min(length, _editor.Text.Length - start);
            if (_editor is TextBox text) text.Select(start, length);
            else if (_editor is ComboBox combo && ((RibbonComboBoxItem)_item).IsEditable) combo.Select(start, length);
        }
        private void ReadNativeValue(bool selection = false)
        {
            if (_applying || _item.IsDisposed) return;
            _changingValue = true;
            try
            {
                object before = _value.CaptureEdit();
                if (_editor is ComboBox combo && _item is RibbonComboBoxItem model)
                {
                    if (model.IsEditable && !selection) model.Value = combo.Text;
                    else if (combo.SelectedIndex >= 0) model.SelectedIndex = combo.SelectedIndex;
                    else if (model.IsEditable) model.Value = combo.Text;
                    else model.SelectedIndex = -1;
                }
                else _value.Value = _editor.Text;
                _dirty |= _value.IsEditChanged(before);
            }
            finally { _changingValue = false; }
        }
        internal void Present(Control surface, RibbonTarget target)
        {
            SyncQuickAccess();
            _editor.AccessibleName = _item.AccessibleName.Length > 0 ? _item.AccessibleName : _item.DisplayText;
            _editor.AccessibleDescription = _item.AccessibleDescription;
            if (!_item.EffectiveEnabled && ListOpen) CloseChoice(true);
            if (!_item.EffectiveEnabled && _dirty && !TryCommit()) CancelEdit();
            if (IsDisposed) return;
            bool arriving = _presentation is null || !ReferenceEquals(Parent, surface);
            var previousBounds = Bounds;
            var previousEditorBounds = _editor.Bounds;
            var previousClip = _clip;
            var (start, length) = Selection;
            _applying = true;
            try
            {
                bool external = _value.IsEditChanged(_lastModel);
                if (external && !_changingValue) CloseChoice(false);
                if (_editor is ComboBox native && _item is RibbonComboBoxItem choice)
                {
                    external |= _choicesVersion != choice.ChoicesVersion;
                    PrepareChoices(native, choice);
                }
                if (!ReferenceEquals(Parent, surface))
                {
                    _ribbon.Editors.CloseTextMenu(_editor);
                    CloseChoice(true);
                    Visible = false;
                    Parent = surface;
                }
                Font = _ribbon.Font;
                BackColor = ReferenceEquals(surface, _ribbon) ? _ribbon.Theme.Surface : _ribbon.Theme.PopupColor;
                Bounds = target.Bounds;
                _labelWidth = target.LabelWidth;
                var clip = Rectangle.Intersect(target.Bounds, target.Clip);
                clip.Offset(-target.Bounds.X, -target.Bounds.Y);
                if (_clip != clip)
                {
                    _clip = clip;
                    var previous = _ownedRegion;
                    Region = _ownedRegion = new Region(clip);
                    previous?.Dispose();
                }
                var field = _field = EditorFieldBounds;
                if (_editor is NativeComboBox nativeCombo)
                {
                    nativeCombo.ApplyMetrics();
                    // Owner-drawn selection height can exceed PreferredHeight,
                    // especially in Touch. Center the actual native control in
                    // its painted field without requesting another native resize.
                    nativeCombo.SetBounds(field.Left, field.Top + (field.Height - nativeCombo.Height) / 2,
                        field.Width, nativeCombo.Height, BoundsSpecified.Location | BoundsSpecified.Width);
                    nativeCombo.ClipToText();
                }
                else
                {
                    _editor.RightToLeft = _ribbon.IsRtl ? RightToLeft.Yes : RightToLeft.No;
                    var text = RibbonEditorLayout.TextBounds(field, _ribbon.DeviceDpi, _ribbon.Theme);
                    _editor.Bounds = new(text.Left, field.Top + (field.Height - Font.Height) / 2,
                        text.Width, Font.Height);
                }
                if (Choice is { } currentChoice && !currentChoice.Matches(_quickOpener is null ? RectangleToScreen(field) : ScreenField)) CloseChoice(true);
                if (IsDisposed) return;
                if (_editor is ComboBox combo && _item is RibbonComboBoxItem model)
                {
                    if (combo.SelectedIndex != model.SelectedIndex) combo.SelectedIndex = model.SelectedIndex;
                    if (model.IsEditable && combo.Text != model.Value)
                    {
                        // ComboBox.Text also selects case-insensitive matches.
                        // Preserve exact free text and its explicit -1 selection.
                        if (model.SelectedIndex < 0 && combo.IsHandleCreated) ComboBoxNative.SetEditableText(combo, model.Value);
                        else combo.Text = model.Value;
                    }
                    combo.MaxLength = model.MaxLength;
                    Choice?.Select(model.SelectedIndex);
                }
                else if (_editor is TextBox text && _item is RibbonTextBoxItem textItem)
                {
                    if (text.Text != textItem.Value) text.Text = textItem.Value;
                    text.ReadOnly = textItem.ReadOnly;
                    text.MaxLength = textItem.MaxLength;
                }
                if (Selection != (start, length)) SelectText(start, length);
                if (external && !_changingValue)
                {
                    _accepted = _value.CaptureEdit();
                    _dirty = false;
                }
                _lastModel = _value.CaptureEdit();
                // Disabled EDIT text remains Windows-owned. The theme's disabled
                // role applies to our label/frame glyphs and owner-drawn selection.
                _editor.ForeColor = _item.EffectiveEnabled ? _ribbon.Theme.EditorTextColor : SystemColors.GrayText;
                _editor.BackColor = _ribbon.Theme.EditorBackgroundFor(_item.EffectiveEnabled);
                Enabled = _item.EffectiveEnabled;
            }
            finally { _applying = false; }
            SetBackdrop(_ribbon.HasWindowBackdrop);
            Visible = true;
            _ribbon.Editors.UpdateTextMenu(_editor, _editor is TextBox { ReadOnly: true });
            // Layout/popup synchronization does not itself change a field's
            // drawing. Focus, hover, press and list changes invalidate separately.
            var next = new Presentation(surface, Bounds, _labelWidth, _clip, _ribbon.Theme, _ribbon.Painter, Font,
                _ribbon.Density, _ribbon.DeviceDpi, _item.Text, _lastModel,
                _item is RibbonComboBoxItem choices ? choices.ChoicesVersion : -1,
                _item is RibbonComboBoxItem { IsEditable: true }, _item is RibbonTextBoxItem { ReadOnly: true }, ((IRibbonEditorItem)_item).FillMenuWidth,
                _item.EffectiveEnabled, _ribbon.HasWindowBackdrop, _ribbon.LayoutMode, _ribbon.IsRtl);
            if (_presentation != next)
            {
                // Renderer/palette changes also refresh the child-owned text;
                // ordinary frame state updates leave its pixels alone.
                bool selectionPaintChanged = _editor is ComboBox { DropDownStyle: ComboBoxStyle.DropDownList }
                    && (_presentation?.Renderer != next.Renderer || _presentation?.Theme != next.Theme);
                _presentation = next; InvalidateFrame();
                if (selectionPaintChanged) _editor.Invalidate();
            }
            if (_backdropOpacity is not null && _ribbon.BackdropBodyMasked)
                _backdropEditorMoved |= arriving || previousBounds != Bounds || previousEditorBounds != _editor.Bounds || previousClip != _clip;
            // Showing a retained presenter must also refresh its native text
            // subtree, not leave that work until after the tab motion uncovers it.
            if (arriving && IsHandleCreated) RibbonDrawingHold.Repaint(Handle);
        }
        internal void Park()
        {
            _ribbon.Editors.CloseTextMenu(_editor);
            _presentation = null;
            SyncQuickAccess();
            if (_quickOpener is null)
            {
                CloseChoice(true);
                if (_dirty && !TryCommit()) CancelEdit();
            }
            if (IsDisposed) return;
            var (start, length) = Selection;
            bool focused = _editor.ContainsFocus;
            Visible = false;
            if (!ReferenceEquals(Parent, _ribbon)) Parent = _ribbon;
            SelectText(start, length);
            _editing = false;
            if (focused && _ribbon.CanFocus) _ribbon.Focus();
        }
        internal void Release(Control surface)
        {
            if (ReferenceEquals(_quickOpener, surface)) CloseChoice(true);
            if (ReferenceEquals(Parent, surface)) Park();
        }
        private void SyncQuickAccess()
        {
            if (_quickOpener is null || _changingValue || _ending) return;
            if (_value.IsEditChanged(_lastModel) || _item is RibbonComboBoxItem combo && combo.ChoicesVersion != _listChoicesVersion)
            {
                CloseChoice(false); _accepted = _lastModel = _value.CaptureEdit(); _dirty = false;
                return;
            }
            if (!ProjectedAvailable() || Choice is { } choice && !choice.Matches(ScreenField)) CloseChoice(true);
        }
        private bool ProjectedAvailable()
        {
            if (_quickOpener is not { IsDisposed: false, Visible: true } || _item.IsDisposed || !_item.EffectiveEnabled || !_item.Visible) return false;
            var targets = _quickOpener is RibbonPopupSurface popup ? popup.Targets : _ribbon.Snapshot.Targets;
            var target = targets.FirstOrDefault(t => ReferenceEquals(t.Element, QuickReference ?? (RibbonElement)_item));
            return target is not null && target.Enabled && !target.VisibleBounds.IsEmpty && target.VisibleBounds == _quickAnchor
                && (QuickReference is { } reference ? RibbonQuickAccess.Available(reference) && ReferenceEquals(reference.Source, _item) : target.Size == RibbonItemSize.Small);
        }
        internal void OpenProjected(RibbonQuickAccessComboBoxReference? reference, Control opener, Rectangle anchor)
        {
            if (_item is not RibbonComboBoxItem model || IsDisposed) return;
            QuickReference = reference; _quickOpener = opener; _quickAnchor = anchor;
            _accepted = _lastModel = _value.CaptureEdit(); _listStart = _accepted; _dirty = false; _listChoicesVersion = model.ChoicesVersion;
            Choice = new(_ribbon, model, opener.RectangleToScreen(anchor), index =>
            {
                if (IsDisposed || !ProjectedAvailable()) return;
                var before = _value.CaptureEdit(); _changingValue = true;
                try { model.SelectedIndex = index; _dirty |= _value.IsEditChanged(before); _lastModel = _value.CaptureEdit(); }
                finally { _changingValue = false; }
            }, () =>
            {
                if (!CommitAndCloseList()) CloseChoice(true);
                FocusChoiceOpener(reference, opener);
            }, () => CloseChoice(true), opener is RibbonPopupSurface);
            _ribbon.AccessibilityChanged();
            _ribbon.Invalidate(); opener.Invalidate();
        }
        private void FocusChoiceOpener(RibbonQuickAccessComboBoxReference? reference, Control? opener)
        {
            if (IsDisposed || _ribbon.IsDisposed) return;
            if (reference is null)
            {
                if (opener is RibbonPopupSurface { IsDisposed: false } compactPopup) compactPopup.FocusElement(_item, enterEditor: false);
                else if (opener is { IsDisposed: false }) _ribbon.FocusElement(_item, enterEditor: false);
                else FocusEditor();
                return;
            }
            if (opener is RibbonPopupSurface { IsDisposed: false } popup && RibbonQuickAccess.Available(reference)) popup.FocusElement(reference);
            else if (opener is { IsDisposed: false } && RibbonQuickAccess.Available(reference)) _ribbon.FocusElement(reference, enterEditor: false);
        }
        internal bool FocusEditor()
        {
            if (!Visible || !Enabled) return false;
            var (start, length) = Selection;
            bool focused = _editor.Focus();
            SelectText(start, length);
            return focused;
        }
        private void BeginEdit()
        {
            if (!_editing && !_dirty) _accepted = _value.CaptureEdit();
            _editing = true;
            _ribbon.ExitKeyTips(false);
            if (Parent is RibbonPopupSurface popup) popup.EditorFocused(_item);
            else _ribbon.EditorFocused(_item);
            InvalidateFrame();
        }
        private void ValidateEdit(CancelEventArgs args)
        {
            if (_ending || _item.IsDisposed) return;
            _ending = true;
            try { _value.ValidateEdit(args); }
            finally { _ending = false; }
        }
        private void AcceptEdit()
        {
            if (_ending || _item.IsDisposed) return;
            _ending = true;
            try
            {
                AcceptCore();
            }
            finally { _ending = false; }
        }
        private void AcceptCore()
        {
            bool changed = _value.IsEditChanged(_accepted);
            _accepted = _value.CaptureEdit();
            _dirty = false;
            _value.AcceptEdit(changed);
        }
        internal bool TryCommit()
        {
            if (_ending || _item.IsDisposed) return true;
            _ending = true;
            try
            {
                var reference = QuickReference;
                var projectedOpener = _quickOpener;
                var args = new CancelEventArgs();
                _value.ValidateEdit(args);
                if (args.Cancel || IsDisposed || _item.IsDisposed) return false;
                if (reference is not null && (!ReferenceEquals(reference, QuickReference) || !ReferenceEquals(reference.Source, _item) || !RibbonQuickAccess.Available(reference)))
                { CloseChoice(true); return false; }
                if (projectedOpener is not null && (!ReferenceEquals(projectedOpener, _quickOpener) || !ProjectedAvailable()))
                { CloseChoice(true); return false; }
                if (projectedOpener is not null && _item is RibbonComboBoxItem model && model.ChoicesVersion != _listChoicesVersion)
                { CloseChoice(false); return false; }
                // Accepted callbacks may close/reparent this presentation. They
                // must not roll a successfully committed list preview back.
                _listStart = null;
                AcceptCore();
                return true;
            }
            finally { _ending = false; }
        }
        private void CancelEdit()
        {
            _ending = true;
            try { _dirty = false; _changingValue = true; _value.CancelEdit(_accepted); }
            finally { _ending = false; _changingValue = false; }
        }
        private void RestoreList()
        {
            if (_listStart is not { } start || IsDisposed || _item.IsDisposed) return;
            _listStart = null;
            _changingValue = true;
            try { _value.CancelEdit(start); _dirty = _value.IsEditChanged(_accepted); }
            finally { _changingValue = false; }
        }
        private void CloseChoice(bool cancel)
        {
            if (Choice is null && QuickReference is null && _quickOpener is null && _listStart is null) return;
            var popup = Choice;
            Choice = null;
            var opener = _quickOpener;
            QuickReference = null; _quickOpener = null;
            if (cancel) RestoreList();
            _listStart = null;
            popup?.Dispose();
            if (!IsDisposed) InvalidateFrame();
            if (!_ribbon.Disposing && !_ribbon.IsDisposed) _ribbon.AccessibilityChanged();
            if (opener is { IsDisposed: false }) opener.Invalidate();
            _ribbon.Invalidate();
        }
        internal void SetDropDown(bool open)
        {
            if (_editor is not ComboBox combo || IsDisposed) return;
            if (!open) { CloseChoice(true); return; }
            _ribbon.Editors.CloseTextMenu(_editor);
            if (_quickOpener is not null) CloseChoice(true);
            if (ListOpen || !Visible || !Enabled || !combo.CanFocus) return;
            _ribbon.Editors.CloseLists(_item);
            _ribbon.Popups.PrepareChoice(Parent!);
            if (IsDisposed || !Visible || !_item.EffectiveEnabled) return;
            _listStart = _value.CaptureEdit();
            Choice = new(_ribbon, (RibbonComboBoxItem)_item, RectangleToScreen(_field),
                index => { if (!IsDisposed) combo.SelectedIndex = index; },
                () =>
                {
                    if (!CommitAndCloseList()) CloseChoice(true);
                    if (!IsDisposed) FocusEditor();
                }, () => CloseChoice(true));
            _ribbon.AccessibilityChanged();
            InvalidateFrame();
        }
        internal bool CommitAndCloseList()
        {
            if (!TryCommit()) return false;
            if (!IsDisposed) CloseChoice(false);
            return true;
        }
        internal bool ProcessListKey(Keys keys)
        {
            if (!ListOpen) return false;
            var reference = QuickReference; var opener = _quickOpener;
            if (keys is Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown)
            { Choice!.Move(keys); return true; }
            if (keys == Keys.Escape) { CloseChoice(true); FocusChoiceOpener(reference, opener); return true; }
            if (keys is Keys.Enter or Keys.F4 or (Keys.Alt | Keys.Down) or (Keys.Alt | Keys.Up))
            { CommitAndCloseList(); return true; }
            if (keys is Keys.Tab or (Keys.Tab | Keys.Shift))
            {
                if (CommitAndCloseList() && !IsDisposed)
                {
                    if (reference is null && opener is RibbonPopupSurface { IsDisposed: false } compactPopup) compactPopup.NavigateFromElement(_item, keys);
                    else if (reference is null) NavigateEditor(keys);
                    else if (opener is RibbonPopupSurface { IsDisposed: false } popup) popup.NavigateFromElement(reference, keys);
                    else { _ribbon.FocusElement(reference, enterEditor: false); _ribbon.ProcessRibbonKey(keys); }
                }
                return true;
            }
            return false;
        }
        private void NavigateEditor(Keys keys)
        {
            _ribbon.SetKeyboardFocusCues(true);
            if (Parent is RibbonPopupSurface popup) popup.NavigateFromEditor(_item, keys);
            else
            {
                _ribbon.FocusElement(_item, enterEditor: false);
                _ribbon.ProcessRibbonKey(keys);
            }
        }
        private bool ProcessEditorKey(Keys keys)
        {
            if (keys is Keys.Apps or (Keys.Shift | Keys.F10) && ShowTextMenu(null)) return true;
            if (ProcessListKey(keys)) return true;
            if (_editor is ComboBox && keys is Keys.F4 or (Keys.Alt | Keys.Down))
            {
                SetDropDown(true);
                return true;
            }
            if (keys == Keys.Enter) { TryCommit(); return true; }
            if (keys == Keys.Escape)
            {
                CancelEdit();
                if (IsDisposed) return true;
                if (Parent is RibbonPopupSurface) _ribbon.Popups.CloseTop(true);
                else _ribbon.FocusElement(_item, enterEditor: false);
                return true;
            }
            if (keys is Keys.Tab or (Keys.Tab | Keys.Shift))
            {
                if (!CommitAndCloseList() || IsDisposed) return true;
                NavigateEditor(keys);
                return true;
            }
            return false;
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !FocusEditor()) return;
            if (_editor is ComboBox && _field.Contains(e.Location))
            {
                Capture = true;
                _comboPressed = true;
                InvalidateFrame();
            }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            bool open = _comboPressed && e.Button == MouseButtons.Left && _field.Contains(e.Location);
            _comboPressed = false; Capture = false; InvalidateFrame();
            if (open && _editor is ComboBox) SetDropDown(!ListOpen);
        }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); _comboPressed = false; InvalidateFrame(); }
        private void SetComboHot(bool hot)
        {
            hot &= _item.EffectiveEnabled;
            if (_comboHot == hot) return;
            _comboHot = hot; InvalidateFrame();
        }
        private void UpdateComboHotFromCursor() => SetComboHot(_field.Contains(PointToClient(MousePosition)));
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (_editor is ComboBox) SetComboHot(_field.Contains(e.Location)); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (_editor is ComboBox) UpdateComboHotFromCursor(); }
        private void InvalidateFrame()
        {
            if (_editor is not ComboBox { IsHandleCreated: true, Visible: true }) { Invalidate(); return; }
            // The native selection owns these pixels. Repainting label/frame
            // states over them can expose a cleared child in a composed frame.
            using var frame = new Region(ClientRectangle);
            using var text = _editor.Region?.Clone() ?? new Region(_editor.ClientRectangle);
            text.Translate(_editor.Left, _editor.Top);
            frame.Exclude(text);
            Invalidate(frame);
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            if (ReferenceEquals(Parent, _ribbon) && _ribbon.Theme.BodyBackground is not null)
            {
                // Use the full body origin so gradients continue behind editor
                // labels instead of restarting inside each native presenter.
                var bounds = _ribbon.Snapshot.BodyFrameBounds;
                bounds.Offset(-Left, -Top);
                _ribbon.Painter.DrawBody(new(e.Graphics, bounds, _ribbon.Theme, Font, _ribbon.DeviceDpi)
                    { Density = _ribbon.Density, SuppressShadow = true });
            }
            else if (Parent is RibbonPopupSurface { BodyLayout: not null } popup &&
                     _ribbon.Theme.BodyAppearance?.UseBodyFillWhenMinimized == true)
            {
                // The temporary tab paints its body across the entire popup client area.
                var bounds = popup.ClientRectangle;
                bounds.Offset(-Left, -Top);
                _ribbon.Painter.DrawSurface(new(e.Graphics, ClientRectangle, _ribbon.Theme, Font, popup.DeviceDpi)
                {
                    Density = _ribbon.Density, RightToLeft = _ribbon.IsRtl,
                    IsMinimizedBody = true, BackgroundBounds = bounds
                }, popup: true);
            }
        }
        private bool IsMenuEditor => Parent is RibbonPopupSurface { UsesMenuEditorGutter: true };
        private Rectangle Place(Rectangle bounds) => _ribbon.IsRtl ? RibbonDirection.Mirror(bounds, ClientRectangle) : bounds;

        private Rectangle LogicalContent => RibbonEditorLayout.ContentBounds(ClientRectangle, _item, _ribbon.DeviceDpi,
            _ribbon.Density, _ribbon.Theme, IsMenuEditor);

        private Rectangle EditorContentBounds => Place(LogicalContent);

        private Rectangle EditorFieldBounds => Place(RibbonEditorLayout.Field(LogicalContent, _item, _labelWidth,
            Font, _ribbon.DeviceDpi, SimplifiedInline, IsMenuEditor));

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var context = new RibbonPaintContext(e.Graphics, EditorContentBounds, _ribbon.Theme, Font, _ribbon.DeviceDpi,
                Hot: _item.EffectiveEnabled && (_editor is ComboBox ? _comboHot : _field.Contains(PointToClient(MousePosition))),
                Pressed: _item.EffectiveEnabled && _comboPressed, Focused: _editor.ContainsFocus) { Density = _ribbon.Density, RightToLeft = _ribbon.IsRtl };
            var field = EditorFieldBounds;
            if (_item is RibbonTextBoxItem text) _ribbon.Painter.DrawTextBox(context, text, field);
            else _ribbon.Painter.DrawComboBox(context, (RibbonComboBoxItem)_item, field);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { _ribbon.Editors.CloseTextMenu(_editor); _backdropOpacity?.Dispose(); _backdropOpacity = null; CloseChoice(false); Region = null; _ownedRegion?.Dispose(); _ownedRegion = null; }
            base.Dispose(disposing);
        }
        private sealed class NativeTextBox(Presenter presenter) : TextBox
        {
            // The presenter owns these child windows. Update their reading
            // styles in place so changing direction keeps the edit session.
            protected override void OnRightToLeftChanged(EventArgs e) { if (IsHandleCreated) UpdateStyles(); }

            protected override bool ProcessCmdKey(ref Message msg, Keys keyData) =>
                presenter.ProcessEditorKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
            protected override void WndProc(ref Message m)
            {
                if (!presenter.ProcessTextContext(ref m)) base.WndProc(ref m);
            }
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); presenter.BeginEdit(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); presenter.EndEditorFocus(); presenter.Invalidate(); }
            protected override void OnHandleDestroyed(EventArgs e) { presenter._ribbon.Editors.CloseTextMenu(this); base.OnHandleDestroyed(e); }
            protected override void OnValidating(CancelEventArgs e) { base.OnValidating(e); presenter.ValidateEdit(e); }
            protected override void OnValidated(EventArgs e) { base.OnValidated(e); presenter.AcceptEdit(); }
        }
        private sealed class NativeComboBox(Presenter presenter) : ComboBox
        {
            private readonly ComboEditContextWindow _editContext = new(presenter);
            private Rectangle _textClip;
            private Region? _textRegion;
            private int _metricFontHeight = -1;
            private RibbonDensity? _metricDensity;
            internal void ApplyMetrics()
            {
                // Variable drawing keeps padded list rows independent of the
                // compact selection field, which aligns with the TextBox frame.
                bool applying = presenter._applying;
                presenter._applying = true;
                try
                {
                    if (_metricFontHeight == Font.Height && _metricDensity == presenter._ribbon.Density) return;
                    _metricFontHeight = Font.Height; _metricDensity = presenter._ribbon.Density;
                    ItemHeight = Math.Max(Font.Height, RibbonLayoutEngine.Scale(presenter._ribbon.Density == RibbonDensity.Touch ? 28 : 0, presenter._ribbon.DeviceDpi));
                }
                finally { presenter._applying = applying; }
            }
            private Rectangle TextSlot
            {
                get
                {
                    var ribbon = presenter._ribbon;
                    var bounds = RibbonEditorLayout.ComboText(ClientRectangle, ribbon.DeviceDpi, ribbon.Density, ribbon.Theme);
                    return ribbon.IsRtl ? RibbonDirection.Mirror(bounds, ClientRectangle) : bounds;
                }
            }

            internal void ClipToText()
            {
                _editContext.Attach(ComboBoxNative.EditHandle(this));
                ComboBoxNative.SetSelectionDirection(this, presenter._ribbon.IsRtl);
                var text = TextSlot;
                text.Y = (Height - Font.Height) / 2; text.Height = Font.Height;
                if (_textClip != text)
                {
                    _textClip = text;
                    var previous = _textRegion;
                    Region = _textRegion = new Region(text);
                    previous?.Dispose();
                }
                ComboBoxNative.PlaceEdit(this, text, presenter._ribbon.IsRtl);
            }
            protected override void OnMeasureItem(MeasureItemEventArgs e)
            {
                base.OnMeasureItem(e);
                e.ItemHeight = RibbonEditorLayout.ComboRowHeight(Font, presenter._ribbon.DeviceDpi, presenter._ribbon.Density, presenter._ribbon.Theme);
            }
            protected override void OnDropDown(EventArgs e)
            {
                DropDownHeight = RibbonEditorLayout.ComboRowHeight(Font, presenter._ribbon.DeviceDpi, presenter._ribbon.Density, presenter._ribbon.Theme) * Math.Max(1, Math.Min(Items.Count, MaxDropDownItems)) + 2;
                base.OnDropDown(e);
            }
            protected override void OnDrawItem(DrawItemEventArgs e)
            {
                var ribbon = presenter._ribbon;
                var item = (RibbonComboBoxItem)presenter._item;
                var context = new RibbonPaintContext(e.Graphics, e.Bounds, ribbon.Theme, Font, ribbon.DeviceDpi) { Density = ribbon.Density, RightToLeft = ribbon.IsRtl, BackgroundBounds = ClientRectangle };
                if (e.State.HasFlag(DrawItemState.ComboBoxEdit))
                {
                    using var fill = new SolidBrush(ribbon.Theme.EditorBackgroundFor(item.EffectiveEnabled));
                    e.Graphics.FillRectangle(fill, e.Bounds);
                    // DRAWITEM describes the new native selection before the
                    // managed SelectedIndexChanged callback updates the model.
                    // Draw it correctly once instead of queuing a second paint.
                    string value = e.Index >= 0 && e.Index < Items.Count ? GetItemText(Items[e.Index]) ?? "" : "";
                    ribbon.Painter.DrawText(context with { Bounds = TextSlot },
                        value, item.EffectiveEnabled ? ribbon.Theme.EditorTextColor : ribbon.Theme.DisabledColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                }
                else if (e.Index >= 0 && e.Index < item.Items.Count)
                    ribbon.Painter.DrawComboBoxItem(context, item, e.Index, e.State.HasFlag(DrawItemState.Selected));
            }
            protected override void OnHandleCreated(EventArgs e)
            {
                bool applying = presenter._applying;
                presenter._applying = true;
                try
                {
                    base.OnHandleCreated(e);
                    _editContext.Attach(ComboBoxNative.EditHandle(this));
                    ComboBoxNative.SetSelectionDirection(this, presenter._ribbon.IsRtl);
                    var model = (RibbonComboBoxItem)presenter._item;
                    // Handle creation can precede population of the native Items.
                    // Present applies positive indices after copying the choices.
                    if (model.IsEditable && model.SelectedIndex < 0)
                    {
                        SelectedIndex = -1;
                        ComboBoxNative.SetEditableText(this, model.Value);
                    }
                }
                finally { presenter._applying = applying; }
            }
            protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); ApplyMetrics(); }
            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); presenter.SetComboHot(true); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); presenter.UpdateComboHotFromCursor(); }
            protected override void OnMouseDown(MouseEventArgs e) { presenter._comboPressed = true; presenter.InvalidateFrame(); base.OnMouseDown(e); }
            protected override void OnMouseUp(MouseEventArgs e) { presenter._comboPressed = false; presenter.InvalidateFrame(); base.OnMouseUp(e); }
            protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); presenter._comboPressed = false; presenter.InvalidateFrame(); }
            protected override void Dispose(bool disposing)
            {
                if (disposing) { _editContext.Attach(0); Region = null; _textRegion?.Dispose(); _textRegion = null; }
                base.Dispose(disposing);
            }
            protected override void OnHandleDestroyed(EventArgs e)
            {
                _editContext.Attach(0);
                base.OnHandleDestroyed(e);
            }
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == TextContextMenu && DropDownStyle == ComboBoxStyle.DropDown
                    && (m.LParam == -1 || m.WParam == _editContext.Handle) && presenter.ProcessTextContext(ref m)) return;
                if (m.Msg == 0x14F) // CB_SHOWDROPDOWN
                { presenter.SetDropDown(m.WParam != 0); m.Result = 0; return; }
                if (DropDownStyle == ComboBoxStyle.DropDownList && m.Msg is 0x201 or 0x202 or 0x203)
                {
                    var local = new Point(unchecked((short)m.LParam), unchecked((short)(m.LParam.ToInt64() >> 16)));
                    var point = presenter.PointToClient(PointToScreen(local));
                    var args = new MouseEventArgs(MouseButtons.Left, 1, point.X, point.Y, 0);
                    if (m.Msg is 0x201 or 0x203) presenter.OnMouseDown(args); else presenter.OnMouseUp(args);
                    m.Result = 0; return;
                }
                base.WndProc(ref m);
            }
            protected override bool ProcessCmdKey(ref Message msg, Keys keyData) =>
                presenter.ProcessEditorKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); presenter.BeginEdit(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); presenter.EndEditorFocus(); presenter.InvalidateFrame(); }
            protected override void OnValidating(CancelEventArgs e) { base.OnValidating(e); presenter.ValidateEdit(e); }
            protected override void OnValidated(EventArgs e) { base.OnValidated(e); presenter.AcceptEdit(); }
        }
    }
}
