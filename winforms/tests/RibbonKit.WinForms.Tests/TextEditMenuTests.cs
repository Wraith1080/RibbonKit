using System.Globalization;
using System.Runtime.InteropServices;
using RibbonKit.WinForms.Layout;
using Xunit;

namespace RibbonKit.WinForms.Tests;

public sealed class TextEditMenuTests
{
    [Fact]
    public void TextBox_menu_keeps_focus_and_selection_and_uses_native_undo() => FoundationTests.Sta(() =>
    {
        using var form = new Form { Width = 800 };
        var item = new RibbonTextBoxItem { Value = "alpha beta" };
        var ribbon = AddRibbon(form, item);
        form.Show();
        Application.DoEvents();
        item.PerformClick();
        var editor = ribbon.Editors.EditorFor(item)!;
        editor.Select(0, 5);
        int validated = 0, cancelled = 0;
        item.ValueValidating += (_, _) => validated++;
        item.EditCanceled += (_, _) => cancelled++;

        RightClick(editor.Handle);
        var menu = Assert.IsType<RibbonPopupWindow>(FindTextMenu());
        int inset = RibbonPopupFrameMetrics.ContentInset(ribbon.Painter, ribbon.Theme, ribbon.DeviceDpi)
            + RibbonLayoutEngine.Scale(4, ribbon.DeviceDpi);
        Assert.Equal(inset, menu.Items[0].Bounds.Top);
        Assert.Equal(inset, menu.Height - menu.Items[^1].Bounds.Bottom);
        Assert.All(menu.Items.Cast<ToolStripItem>(), row =>
        {
            Assert.Equal(inset, row.Bounds.Left);
            Assert.Equal(inset, menu.Width - row.Bounds.Right);
        });
        Assert.True(editor.Focused);
        Assert.Equal("alpha", editor.SelectedText);
        Assert.False(Command(menu, "TextEditUndo").Enabled);
        var delete = Command(menu, "TextEditDelete");
        using (var bitmap = new Bitmap(menu.Width, menu.Height))
        {
            menu.DrawToBitmap(bitmap, menu.ClientRectangle);
            foreach (var command in menu.Items.OfType<ToolStripMenuItem>())
            {
                // A renderer call alone misses the opaque frame painting over the text.
                var interior = Rectangle.Inflate(command.Bounds, -4, -4);
                int ink = 0;
                for (int y = interior.Top; y < interior.Bottom; y++)
                for (int x = interior.Left; x < interior.Right; x++)
                    if (bitmap.GetPixel(x, y).GetBrightness() < 0.8f) ink++;
                Assert.True(ink > 10, $"{command.Text} has no visible label in {command.Bounds}.");
            }

            var hover = new Point(delete.Bounds.Left + 14, delete.Bounds.Top + delete.Height / 2);
            Color idle = bitmap.GetPixel(hover.X, hover.Y);
            // ToolStrip hover uses the desktop cursor position. Select the row
            // directly to verify its highlight without moving the user's cursor.
            delete.Select();
            Assert.True(delete.Selected);
            menu.DrawToBitmap(bitmap, menu.ClientRectangle);
            Assert.NotEqual(idle, bitmap.GetPixel(hover.X, hover.Y));
        }
        Assert.Equal((nint)3, SendMessage(menu.Handle, 0x0021, form.Handle, 1)); // MA_NOACTIVATE
        Click(menu, delete);
        Assert.Null(FindTextMenu());
        Assert.Equal(" beta", item.Value);
        Assert.True(editor.Focused);

        Assert.True(DispatchKey(editor, Keys.Apps));
        menu = Assert.IsType<RibbonPopupWindow>(FindTextMenu());
        Assert.True(Command(menu, "TextEditUndo").Enabled);
        Assert.True(DispatchKey(editor, Keys.Home));
        Assert.True(DispatchKey(editor, Keys.Enter));
        Assert.Equal("alpha beta", item.Value);
        Assert.Null(FindTextMenu());

        Assert.True(DispatchShiftF10(editor));
        Assert.NotNull(FindTextMenu());
        Assert.True(DispatchKey(editor, Keys.Escape));
        Assert.Null(FindTextMenu());
        Assert.True(editor.Focused);
        Assert.Equal(0, validated);
        Assert.Equal(0, cancelled);
    });

    [Fact]
    public void Editable_ComboBox_menu_uses_child_edit_and_preserves_the_parent_flyout() => FoundationTests.Sta(() =>
    {
        using var form = new Form { Width = 800 };
        var menuSource = new RibbonDropDownItem { Text = "Menu" };
        var item = new RibbonComboBoxItem { IsEditable = true, Value = "custom value" };
        item.Items.AddRange("Alpha", "Beta");
        menuSource.Items.Add(item);
        var ribbon = AddRibbon(form, menuSource);
        form.Show();
        Application.DoEvents();
        menuSource.ShowDropDown();
        var flyout = Assert.IsType<RibbonPopupSurface>(ribbon.Popups.Top);
        var editor = ribbon.Editors.EditorFor(item)!;
        var edit = ComboBoxNative.EditHandle(editor);
        Assert.NotEqual(0, edit);
        Assert.True(editor.ContainsFocus);
        item.ShowDropDown();
        Assert.True(item.IsDropDownOpen);
        editor.Select(0, 6);
        Assert.Equal(6, editor.SelectionLength);
        int validations = 0;
        item.ValueValidating += (_, _) => validations++;

        RightClick(edit);
        Assert.False(item.IsDropDownOpen);
        var menu = Assert.IsType<RibbonPopupWindow>(FindTextMenu());
        Assert.Equal(6, editor.SelectionLength);
        Click(menu, Command(menu, "TextEditDelete"));
        Assert.Equal(" value", item.Value);
        Assert.Equal(-1, item.SelectedIndex);
        Assert.True(editor.ContainsFocus);
        Assert.Same(flyout, ribbon.Popups.Top);
        Assert.Equal(0, validations);

        OpenAtSelection(editor, edit);
        Assert.True(DispatchKey(editor, Keys.Escape));
        Assert.Same(flyout, ribbon.Popups.Top);
        Assert.Equal(" value", item.Value);
        Assert.Null(FindTextMenu());
    });

    [Fact]
    public void Read_only_menu_offers_copy_and_select_all_and_reopens_in_the_current_theme() => FoundationTests.Sta(() =>
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar");
        using var form = new Form { Width = 800 };
        var item = new RibbonTextBoxItem { ReadOnly = true, Value = "Read only" };
        var ribbon = AddRibbon(form, item);
        ribbon.RightToLeft = RightToLeft.Yes;
        var renderer = new MenuRecorder();
        ribbon.Renderer = renderer;
        form.Show();
        Application.DoEvents();
        item.PerformClick();
        var editor = ribbon.Editors.EditorFor(item)!;
        editor.Select(0, 4);

        OpenAtSelection(editor, editor.Handle);
        var menu = Assert.IsType<RibbonPopupWindow>(FindTextMenu());
        Assert.Equal("نسخ", Command(menu, "TextEditCopy").Text);
        Assert.True(Command(menu, "TextEditCopy").Enabled);
        Assert.True(Command(menu, "TextEditSelectAll").Enabled);
        Assert.All(new[] { "TextEditUndo", "TextEditCut", "TextEditPaste", "TextEditDelete" }, key => Assert.False(Command(menu, key).Enabled));

        ribbon.BuiltInTheme = RibbonBuiltInTheme.Office2024Flat;
        ribbon.DarkMode = true;
        Assert.Null(FindTextMenu());
        OpenAtSelection(editor, editor.Handle);
        menu = Assert.IsType<RibbonPopupWindow>(FindTextMenu());
        renderer.Rows.Clear();
        using var bitmap = new Bitmap(menu.Width, menu.Height);
        menu.DrawToBitmap(bitmap, menu.ClientRectangle);
        Assert.Contains(renderer.Rows, context => context.RightToLeft && context.Theme == ribbon.Theme);
        Assert.True(menu.Items.Cast<ToolStripItem>().All(row => menu.ClientRectangle.Contains(row.Bounds)));
        Click(menu, Command(menu, "TextEditSelectAll"));
        Assert.Equal(item.Value, editor.SelectedText);
    });

    private static RibbonControl AddRibbon(Form form, RibbonItem item)
    {
        var group = new RibbonGroup();
        group.Items.Add(item);
        var tab = new RibbonTab();
        tab.Groups.Add(group);
        var ribbon = new RibbonControl();
        ribbon.Tabs.Add(tab);
        form.Controls.Add(ribbon);
        return ribbon;
    }

    private static void OpenAtSelection(Control editor, nint handle)
    {
        var screen = editor.PointToScreen(new(8, editor.Height / 2));
        SendMessage(handle, 0x007B, handle, Pack(screen)); // WM_CONTEXTMENU from right-click
    }

    private static void RightClick(nint edit)
    {
        var point = Pack(new(8, 6));
        SendMessage(edit, 0x0204, 2, point);
        SendMessage(edit, 0x0205, 0, point);
    }

    private static void Click(ToolStripDropDown menu, ToolStripItem item)
    {
        var point = Pack(new(item.Bounds.Left + item.Width / 2, item.Bounds.Top + item.Height / 2));
        SendMessage(menu.Handle, 0x0201, 1, point);
        SendMessage(menu.Handle, 0x0202, 0, point);
    }

    private static nint Pack(Point point) => (nint)((point.Y << 16) | (point.X & 0xFFFF));
    private static bool DispatchKey(Control editor, Keys key)
    {
        var message = Message.Create(editor.Handle, 0x0100, (nint)key, 0);
        return Application.FilterMessage(ref message) || editor.PreProcessMessage(ref message);
    }

    private static bool DispatchShiftF10(Control editor)
    {
        var previous = new byte[256];
        Assert.True(GetKeyboardState(previous));
        var shifted = (byte[])previous.Clone();
        shifted[(int)Keys.ShiftKey] |= 0x80;
        Assert.True(SetKeyboardState(shifted));
        try { return DispatchKey(editor, Keys.F10); }
        finally { SetKeyboardState(previous); }
    }

    private static ToolStripMenuItem Command(ToolStripDropDown menu, string key) =>
        Assert.Single(menu.Items.OfType<ToolStripMenuItem>(), row => row.Text == RibbonLocalization.GetString(key));

    private static RibbonPopupWindow? FindTextMenu()
    {
        RibbonPopupWindow? result = null;
        EnumThreadWindows(GetCurrentThreadId(), (window, _) =>
        {
            if (Control.FromHandle(window) is RibbonPopupWindow { Visible: true, Name: "RibbonTextEditMenu" } found) result = found;
            return result is null;
        }, 0);
        return result;
    }

    private sealed class MenuRecorder : RibbonOffice2024Renderer
    {
        internal List<RibbonPaintContext> Rows { get; } = [];
        public override void DrawItem(RibbonPaintContext context, RibbonItem item, RibbonItemSize size, bool menu)
        {
            if (menu && item.Text.Length != 0) Rows.Add(context);
            base.DrawItem(context, item, size, menu);
        }
    }

    private delegate bool WindowVisitor(nint window, nint state);
    [DllImport("user32.dll", EntryPoint = "SendMessageW")] private static extern nint SendMessage(nint window, uint message, nint wParam, nint lParam);
    [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint thread, WindowVisitor visitor, nint state);
    [DllImport("user32.dll")] private static extern bool GetKeyboardState([Out] byte[] state);
    [DllImport("user32.dll")] private static extern bool SetKeyboardState(byte[] state);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
}
