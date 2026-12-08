using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

// The popup is a presentation of native EDIT operations. It never owns the
// value, focus, selection, or undo history of the editor.
internal sealed class RibbonTextEditMenu : IDisposable
{
    private const uint GetSelection = 0x00B0, SetSelection = 0x00B1, CanUndo = 0x00C6, Undo = 0x00C7;
    private const uint Cut = 0x0300, Copy = 0x0301, Paste = 0x0302, Delete = 0x0303;
    private const uint UnicodeText = 13;
    private readonly RibbonControl _ribbon;
    private readonly RibbonPopupWindow _window;
    private readonly Action _close;
    private readonly List<CommandItem> _commands = [];
    private CommandItem? _keyboardItem;
    private readonly Form? _form;
    private readonly RibbonTheme _theme;
    private readonly Rectangle _editorBounds;
    private readonly bool _readOnly, _rtl;
    private readonly int _dpi, _localizationRevision;
    private readonly RibbonDensity _density;

    internal RibbonTextEditMenu(RibbonControl ribbon, Control editor, nint edit, bool readOnly, Action close)
    {
        _ribbon = ribbon;
        Editor = editor;
        EditHandle = edit;
        _readOnly = readOnly;
        _close = close;
        _theme = ribbon.Theme;
        _rtl = ribbon.IsRtl;
        _dpi = ribbon.DeviceDpi;
        _density = ribbon.Density;
        _localizationRevision = RibbonLocalization.Revision;
        _editorBounds = editor.RectangleToScreen(editor.ClientRectangle);
        _window = new(ribbon, () => { }, nonActivating: true, paintFrameBeforeItems: true)
        {
            Name = "RibbonTextEditMenu",
            Font = ribbon.Font,
            LayoutStyle = ToolStripLayoutStyle.VerticalStackWithOverflow,
            CanOverflow = false,
        };
        _window.Closed += OnClose;
        _form = ribbon.FindForm();
        if (_form is not null)
        {
            _form.Deactivate += OnClose;
            _form.LocationChanged += OnClose;
            _form.ResizeBegin += OnClose;
        }
        var (start, end) = Selection(edit);
        bool selected = start != end;
        Add("TextEditUndo", Undo, !readOnly && SendMessage(edit, CanUndo, 0, 0) != 0);
        _window.Items.Add(new SeparatorItem(this));
        Add("TextEditCut", Cut, !readOnly && selected);
        Add("TextEditCopy", Copy, selected);
        Add("TextEditPaste", Paste, !readOnly && IsClipboardFormatAvailable(UnicodeText));
        Add("TextEditDelete", Delete, !readOnly && selected);
        _window.Items.Add(new SeparatorItem(this));
        Add("TextEditSelectAll", SetSelection, GetWindowTextLength(edit) > 0);
    }

    internal Control Editor { get; }
    private nint EditHandle { get; }
    internal bool Matches(bool readOnly) => _readOnly == readOnly && _theme == _ribbon.Theme && _rtl == _ribbon.IsRtl
        && _dpi == _ribbon.DeviceDpi && _density == _ribbon.Density && _window.Font.Equals(_ribbon.Font)
        && _localizationRevision == RibbonLocalization.Revision && _editorBounds == Editor.RectangleToScreen(Editor.ClientRectangle);
    internal bool ContainsPoint(Point screen) => _window.Visible && _window.Bounds.Contains(screen)
        && (_window.Region is null || _window.Region.IsVisible(_window.PointToClient(screen)));

    internal void Show(Point? point)
    {
        var anchor = point is { } mouse ? new Rectangle(mouse, Size.Empty) : _editorBounds;
        var work = Screen.FromRectangle(anchor).WorkingArea;
        int frame = RibbonPopupFrameMetrics.ContentInset(_ribbon.Painter, _theme, _dpi, work.Size);
        int menuPadding = Scale(RibbonMenuMetrics.ContentPadding);
        int horizontalInset = Math.Min(frame + menuPadding, Math.Max(frame, (work.Width - 1) / 2));
        var metrics = RibbonMenuMetrics.For(_density, _theme);
        int width = _commands.Max(item => TextRenderer.MeasureText(item.Text, _window.Font, Size.Empty, TextFormatFlags.NoPrefix).Width);
        width = Math.Max(Scale(metrics.MenuMinimumWidth), width + Scale(metrics.MenuTextInset + metrics.MenuTextRightPadding));
        width = Math.Max(1, Math.Min(width, work.Width - 2 * horizontalInset));
        int height = 0;
        foreach (ToolStripItem item in _window.Items)
        {
            RibbonItem model = item is CommandItem command ? command.Model : ((SeparatorItem)item).Model;
            int row = RibbonMenuLayout.RowHeight(model, width, _window.Font, _dpi, _density, theme: _theme);
            item.Size = new Size(width, row);
            height += row;
        }
        int verticalInset = Math.Min(frame + menuPadding, Math.Max(frame, (work.Height - height) / 2));
        _window.Padding = new Padding(horizontalInset, verticalInset, horizontalInset, verticalInset);
        var bounds = RibbonPopupManager.CalculateBounds(anchor, work, new Size(width + 2 * horizontalInset, height + 2 * verticalInset), false, _dpi, workAreaInset: 0, rtl: _rtl);
        _window.Size = bounds.Size;
        if (point is null) Move(Keys.Home);
        _window.Show(bounds.Location);
    }

    internal bool ProcessKey(Keys keys)
    {
        switch (keys)
        {
            case Keys.Up or Keys.Down or Keys.Home or Keys.End:
                Move(keys);
                return true;
            case Keys.Enter or Keys.Space:
                (_keyboardItem ?? _commands.FirstOrDefault(item => item.Enabled && item.Selected))?.PerformClick();
                return true;
            case Keys.Escape or Keys.Apps or (Keys.Shift | Keys.F10):
                _close();
                return true;
        }
        // Let the editor handle ordinary input again after dismissing the menu.
        if ((keys & Keys.KeyCode) is not (Keys.ShiftKey or Keys.ControlKey)) _close();
        return false;
    }

    private void Add(string key, uint message, bool enabled)
    {
        var item = new CommandItem(this, RibbonLocalization.GetString(key), enabled);
        item.Click += (_, _) =>
        {
            _close();
            if (!Editor.IsDisposed && Editor.IsHandleCreated && Editor.ContainsFocus
                && EditHandle == (Editor is ComboBox combo ? ComboBoxNative.EditHandle(combo) : Editor.Handle))
                SendMessage(EditHandle, message, 0, message == SetSelection ? -1 : 0);
        };
        _commands.Add(item);
        _window.Items.Add(item);
    }

    private void Move(Keys keys)
    {
        var enabled = _commands.Where(item => item.Enabled).ToArray();
        if (enabled.Length == 0) return;
        int current = Array.IndexOf(enabled, _keyboardItem);
        int next = keys switch
        {
            Keys.Home => 0,
            Keys.End => enabled.Length - 1,
            Keys.Up => current <= 0 ? enabled.Length - 1 : current - 1,
            _ => (current + 1) % enabled.Length,
        };
        ClearKeyboardItem();
        _keyboardItem = enabled[next];
        _keyboardItem.Invalidate();
    }

    private void ClearKeyboardItem()
    {
        var previous = _keyboardItem;
        _keyboardItem = null;
        previous?.Invalidate();
    }

    private int Scale(int value) => RibbonLayoutEngine.Scale(value, _dpi);
    private void Paint(Graphics graphics, Size size, RibbonItem model, bool hot = false, bool pressed = false, bool focused = false) =>
        _ribbon.Painter.DrawItem(new(graphics, new(Point.Empty, size), _theme, _window.Font, _dpi,
            Hot: hot, Pressed: pressed, Focused: focused) { Density = _density, RightToLeft = _rtl }, model, RibbonItemSize.Medium, menu: true);

    private void OnClose(object? sender, EventArgs e) => _close();
    public void Dispose()
    {
        _window.Closed -= OnClose;
        if (_form is not null)
        {
            _form.Deactivate -= OnClose;
            _form.LocationChanged -= OnClose;
            _form.ResizeBegin -= OnClose;
        }
        _window.Dispose();
    }

    private sealed class CommandItem : ToolStripMenuItem
    {
        private readonly RibbonTextEditMenu _menu;
        internal RibbonButtonItem Model { get; }
        internal CommandItem(RibbonTextEditMenu menu, string text, bool enabled) : base(text)
        {
            _menu = menu;
            Model = new() { Text = text, Enabled = enabled };
            Enabled = enabled;
            AutoSize = false;
            Margin = Padding.Empty;
        }
        protected override void OnMouseMove(MouseEventArgs e) { _menu.ClearKeyboardItem(); base.OnMouseMove(e); }
        protected override void OnPaint(PaintEventArgs e) => _menu.Paint(e.Graphics, Size, Model,
            hot: Selected && _menu._keyboardItem is null, pressed: Pressed, focused: ReferenceEquals(this, _menu._keyboardItem));
        protected override void Dispose(bool disposing) { if (disposing) Model.Dispose(); base.Dispose(disposing); }
    }

    private sealed class SeparatorItem : ToolStripSeparator
    {
        private readonly RibbonTextEditMenu _menu;
        internal RibbonMenuSeparatorItem Model { get; } = new();
        internal SeparatorItem(RibbonTextEditMenu menu) { _menu = menu; AutoSize = false; Margin = Padding.Empty; }
        protected override void OnPaint(PaintEventArgs e) => _menu.Paint(e.Graphics, Size, Model);
        protected override void Dispose(bool disposing) { if (disposing) Model.Dispose(); base.Dispose(disposing); }
    }

    private static (int Start, int End) Selection(nint handle)
    {
        SendGetSelection(handle, GetSelection, out int start, out int end);
        return (start, end);
    }
    [DllImport("user32.dll", EntryPoint = "SendMessageW")] private static extern nint SendMessage(nint handle, uint message, nint wParam, nint lParam);
    [DllImport("user32.dll", EntryPoint = "SendMessageW")] private static extern nint SendGetSelection(nint handle, uint message, out int start, out int end);
    [DllImport("user32.dll", EntryPoint = "GetWindowTextLengthW")] private static extern int GetWindowTextLength(nint handle);
    [DllImport("user32.dll")] private static extern bool IsClipboardFormatAvailable(uint format);
}
