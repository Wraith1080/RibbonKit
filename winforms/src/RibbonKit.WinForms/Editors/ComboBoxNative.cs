using System.Runtime.InteropServices;

namespace RibbonKit.WinForms;

internal static class ComboBoxNative
{
    private const int ExtendedStyle = -20;
    private const int RightToLeftStyles = 0x3000; // WS_EX_RIGHT | WS_EX_RTLREADING

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { internal int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Info
    {
        internal int Size;
        internal Rect Item, Button;
        internal int ButtonState;
        internal nint Combo, Edit, List;
    }
    internal static void SetEditableText(ComboBox combo, string value) => SetWindowText(combo.Handle, value);
    internal static nint EditHandle(ComboBox combo)
    {
        if (!combo.IsHandleCreated || combo.DropDownStyle != ComboBoxStyle.DropDown) return 0;
        var info = new Info { Size = Marshal.SizeOf<Info>() };
        return GetComboBoxInfo(combo.Handle, ref info) ? info.Edit : 0;
    }
    internal static nint ListHandle(ComboBox combo)
    {
        var info = new Info { Size = Marshal.SizeOf<Info>() };
        return GetComboBoxInfo(combo.Handle, ref info) ? info.List : 0;
    }

    internal static Rectangle EditBounds(ComboBox combo)
    {
        var info = new Info { Size = Marshal.SizeOf<Info>() };
        if (!GetComboBoxInfo(combo.Handle, ref info) || info.Edit == 0 || !GetWindowRect(info.Edit, out var edit)) return Rectangle.Empty;
        MapWindowPoints(0, combo.Handle, ref edit, 2);
        return Rectangle.FromLTRB(edit.Left, edit.Top, edit.Right, edit.Bottom);
    }

    internal static void SetSelectionDirection(ComboBox combo, bool rtl)
    {
        if (!combo.IsHandleCreated || combo.DropDownStyle != ComboBoxStyle.DropDownList) return;

        // Move the native button out of the text region without reapplying the
        // WinForms styles that add a scrollbar gutter and change the client origin.
        SetStyle(combo.Handle, ExtendedStyle, RightToLeftStyles, rtl ? RightToLeftStyles : 0);
    }

    internal static void PlaceEdit(ComboBox combo, Rectangle bounds, bool rtl = false)
    {
        if (!combo.IsHandleCreated || combo.DropDownStyle != ComboBoxStyle.DropDown) return;
        var info = new Info { Size = Marshal.SizeOf<Info>() };
        if (GetComboBoxInfo(combo.Handle, ref info) && info.Edit != 0)
        {
            SetStyle(info.Edit, ExtendedStyle, RightToLeftStyles, rtl ? RightToLeftStyles : 0);
            SetStyle(info.Edit, -16, 3, rtl ? 2 : 0); // ES_LEFT / ES_RIGHT
            if (GetWindowRect(info.Edit, out var current))
            {
                MapWindowPoints(0, combo.Handle, ref current, 2);
                if (current.Left == bounds.Left && current.Top == bounds.Top && current.Right == bounds.Right && current.Bottom == bounds.Bottom) return;
            }
            SetWindowPos(info.Edit, 0, bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x14); // no z-order or activation change
        }
    }
    private static void SetStyle(nint window, int index, int mask, int value)
    {
        int current = GetWindowLong(window, index);
        int next = (current & ~mask) | value;
        if (next != current)
        {
            SetWindowLong(window, index, next);
            InvalidateRect(window, 0, true);
        }
    }
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint window, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(nint window, int index, int value);
    [DllImport("user32.dll")] private static extern bool InvalidateRect(nint window, nint bounds, bool erase);
    [DllImport("user32.dll")] private static extern bool GetComboBoxInfo(nint hwnd, ref Info info);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll")] private static extern int MapWindowPoints(nint from, nint to, ref Rect rect, uint points);
    [DllImport("user32.dll", EntryPoint = "SetWindowTextW", CharSet = CharSet.Unicode)] private static extern bool SetWindowText(nint hwnd, string text);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
}
