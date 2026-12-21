namespace RibbonKit.WinForms;

internal sealed partial class RibbonEditorManager
{
    private RibbonTextEditMenu? _textMenu;

    internal bool TextMenuContains(Point screen) => _textMenu?.ContainsPoint(screen) == true;
    internal bool ProcessTextMenuKey(Keys keys) => _textMenu?.ProcessKey(keys) == true;

    private void ShowTextMenu(Control editor, nint edit, bool readOnly, Point? screen)
    {
        CloseTextMenu();
        var menu = new RibbonTextEditMenu(ribbon, editor, edit, readOnly, () => CloseTextMenu(editor));
        _textMenu = menu;
        try { menu.Show(screen); }
        catch { CloseTextMenu(editor); throw; }
    }

    internal void CloseTextMenu(Control? editor = null)
    {
        if (_textMenu is not { } menu || editor is not null && !ReferenceEquals(editor, menu.Editor)) return;
        _textMenu = null;
        menu.Dispose();
    }

    private void UpdateTextMenu(Control editor, bool readOnly)
    {
        if (_textMenu is { } menu && ReferenceEquals(menu.Editor, editor) && (!editor.Enabled || !menu.Matches(readOnly)))
            CloseTextMenu(editor);
    }

    private sealed partial class Presenter
    {
        private const int TextContextMenu = 0x007B;

        private bool ProcessTextContext(ref Message message)
        {
            if (message.Msg != TextContextMenu) return false;
            var position = message.LParam;
            Point? screen = position == -1 ? null : new Point(unchecked((short)position), unchecked((short)(position.ToInt64() >> 16)));
            if (!ShowTextMenu(screen)) return false;
            message.Result = 0;
            return true;
        }

        private bool ShowTextMenu(Point? screen)
        {
            if (IsDisposed || !Visible || !_item.EffectiveEnabled || _ribbon.IsInDesignMode || _ribbon.IsBackstageOpen
                || _editor.ContextMenuStrip is not null || !_editor.IsHandleCreated
                || _item is RibbonComboBoxItem { IsEditable: false }) return false;

            _ribbon.SettleMotion();
            if (IsDisposed || !Visible) return true;
            if (!_editor.ContainsFocus && !FocusEditor()) return true;
            CloseChoice(true);
            if (IsDisposed || !_editor.IsHandleCreated || !_editor.ContainsFocus) return true;
            nint edit = _editor is ComboBox combo ? ComboBoxNative.EditHandle(combo) : _editor.Handle;
            if (edit == 0) return false;

            _ribbon.ExitKeyTips(false);
            _ribbon.ScreenTips.Cancel();
            _ribbon.Editors.ShowTextMenu(_editor, edit, _editor is TextBox { ReadOnly: true }, screen);
            return true;
        }

        private void EndEditorFocus()
        {
            _ribbon.Editors.CloseTextMenu(_editor);
            _editing = false;
        }

        // Right-click reaches the ComboBox's EDIT HWND before the managed ComboBox.
        private sealed class ComboEditContextWindow(Presenter presenter) : NativeWindow
        {
            internal void Attach(nint handle)
            {
                if (Handle == handle) return;
                if (Handle != 0)
                {
                    presenter._ribbon.Editors.CloseTextMenu(presenter._editor);
                    ReleaseHandle();
                }
                if (handle != 0) AssignHandle(handle);
            }

            protected override void WndProc(ref Message message)
            {
                if (!presenter.ProcessTextContext(ref message)) base.WndProc(ref message);
            }
        }
    }
}
