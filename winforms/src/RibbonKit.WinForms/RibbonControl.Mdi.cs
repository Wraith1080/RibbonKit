using RibbonKit.WinForms.Layout;

namespace RibbonKit.WinForms;

internal enum RibbonMdiAction { Minimize, Restore, Close }

internal sealed class RibbonMdiButton(RibbonMdiAction action) : RibbonButtonItem
{
    internal RibbonMdiAction Action { get; } = action;
}

public partial class RibbonControl
{
    private Form? _mdiCaptionChild;
    private bool _mdiCaptionCanMinimize;
    private RibbonMdiButton[]? _mdiCaptionButtons;

    internal IEnumerable<RibbonMdiButton> MdiCaptionItems =>
        _mdiCaptionChild is null || IsModal || IsBackstageOpen || _mdiCaptionButtons is null ? []
            : _mdiCaptionButtons.Skip(_mdiCaptionCanMinimize ? 0 : 1);

    internal Icon? MdiCaptionIcon => !IsModal && !IsBackstageOpen && _mdiCaptionChild is { ShowIcon: true, IsDisposed: false } child
        ? child.Icon : null;

    internal void SetMdiCaptionChild(Form? child)
    {
        bool minimize = child?.MinimizeBox == true;
        if (ReferenceEquals(_mdiCaptionChild, child) && _mdiCaptionCanMinimize == minimize) return;
        _mdiCaptionChild = child;
        _mdiCaptionCanMinimize = minimize;
        if (child is not null && _mdiCaptionButtons is null)
        {
            _mdiCaptionButtons =
            [
                CreateMdiButton(RibbonMdiAction.Minimize, "MdiMinimize"),
                CreateMdiButton(RibbonMdiAction.Restore, "MdiRestore"),
                CreateMdiButton(RibbonMdiAction.Close, "MdiClose")
            ];
        }
        ModelChanged(preservePopups: true);
    }

    private RibbonMdiButton CreateMdiButton(RibbonMdiAction action, string textKey)
    {
        var button = new RibbonMdiButton(action) { DefaultTextKey = textKey, Parent = this };
        button.Click += (_, _) => InvokeMdiCaptionAction(action);
        return button;
    }

    private void InvokeMdiCaptionAction(RibbonMdiAction action)
    {
        if (_mdiCaptionChild is not { IsDisposed: false, Disposing: false, WindowState: FormWindowState.Maximized, ControlBox: true } child
            || WindowHost is not { } host || !ReferenceEquals(host.ActiveMdiChild, child) || !ReferenceEquals(child.MdiParent, host)) return;
        switch (action)
        {
            case RibbonMdiAction.Minimize when child.MinimizeBox:
                child.WindowState = FormWindowState.Minimized;
                break;
            case RibbonMdiAction.Restore:
                child.WindowState = FormWindowState.Normal;
                break;
            case RibbonMdiAction.Close:
                child.Close();
                break;
        }
    }
}
