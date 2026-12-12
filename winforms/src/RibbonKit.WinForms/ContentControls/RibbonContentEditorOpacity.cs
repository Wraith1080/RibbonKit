using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RibbonKit.WinForms;

// Redirect native input controls into an opaque surface over material while
// retaining their HWNDs and selection.
internal sealed class RibbonContentEditorOpacity
{
    private static readonly ConditionalWeakTable<Control, RibbonContentEditorOpacity> Editors = new();
    private readonly Control _control;
    private RibbonDrawingHold? _hold;
    private bool _refreshing;

    private RibbonContentEditorOpacity(Control control)
    {
        _control = control;
        control.HandleCreated += (_, _) => Refresh();
        control.HandleDestroyed += (_, _) => _hold = null;
        control.ParentChanged += (_, _) => Refresh();
        if (control is TabPage page) page.BackColorChanged += (_, _) => Refresh();
    }

    internal static void Attach(Control control) => Editors.GetValue(control, static editor => new(editor)).Refresh();

    internal static void Refresh(Control control)
    {
        if (Editors.TryGetValue(control, out var editor)) editor.Refresh();
    }

    private void Refresh()
    {
        if (_refreshing || !_control.IsHandleCreated || _control.IsDisposed || _control.Disposing) return;
        _refreshing = true;
        try
        {
            var host = RibbonBackdropPanel.FindHost(_control);
            if (host is not { HasWindowBackdrop: true, IsHandleCreated: true } ||
                _control is ComboBox { DropDownStyle: not ComboBoxStyle.DropDown } ||
                _control is TabPage { BackColor.A: not 255 } ||
                GetAncestor(_control.Handle, 2) != host.Handle || HasOpaquePanel())
            {
                var hold = _hold;
                _hold = null;
                hold?.Dispose();
                return;
            }
            if (_hold is not null || RibbonDrawingHold.HasOpacity(_control.Handle)) return;
            try
            {
                // Layered backing keeps ListView rows and headers visible on
                // material. WS_EX_COMPOSITED makes the native header repaint continuously.
                _hold = RibbonDrawingHold.Create(_control.Handle, 255, compositeChildren: _control is ComboBox);
                RibbonDrawingHold.Repaint(_control.Handle);
            }
            catch (Win32Exception error) { host.BackdropPaintFailed(error); }
        }
        finally { _refreshing = false; }
    }

    private bool HasOpaquePanel()
    {
        // A retained Backstage page owns composition even when its drawing
        // layer is released while closed. Nesting editor layers freezes their pixels on reopen.
        for (var parent = _control.Parent; parent is not null && parent is not Form; parent = parent.Parent)
            if (parent is RibbonBackdropPanel or RibbonBackstageSurface.PageSlot) return true;
        return false;
    }

    [DllImport("user32.dll")] private static extern nint GetAncestor(nint window, uint flags);
}
