using System.Runtime.InteropServices;

namespace RibbonKit.WinForms;

internal sealed class RibbonMdiWorkspace : NativeWindow, IDisposable
{
    private const int ExtendedStyle = -20, ClientEdge = 0x200, StyleChanging = 0x7c;
    private readonly Color _originalColor;
    private Color _workspaceColor;
    private bool _hadEdge;

    internal RibbonMdiWorkspace(MdiClient client)
    {
        Client = client;
        _originalColor = client.BackColor;
        client.HandleCreated += Attach;
        client.HandleDestroyed += Detach;
    }

    internal MdiClient Client { get; }

    internal void Refresh(RibbonTheme theme)
    {
        if (Client.IsDisposed || Client.Disposing) return;
        if (Handle == 0) Attach(null, EventArgs.Empty);
        // Respect an authored application color. When we own the default,
        // follow the palette through live theme and high-contrast changes.
        if (_originalColor != SystemColors.AppWorkspace ||
            Client.BackColor != _originalColor && Client.BackColor != _workspaceColor) return;
        var color = SystemInformation.HighContrast ? SystemColors.AppWorkspace :
            !theme.MdiWorkspaceColor.IsEmpty ? theme.MdiWorkspaceColor :
            RibbonAccentStateSettings.Wash(theme.Foreground, Color.FromArgb(255, theme.Background), .05).Start;
        _workspaceColor = color;
        Client.BackColor = color;
    }

    private void Attach(object? sender, EventArgs e)
    {
        if (!Client.IsHandleCreated) return;
        AssignHandle(Client.Handle);
        int style = GetWindowLong(Handle, ExtendedStyle);
        _hadEdge = (style & ClientEdge) != 0;
        if (_hadEdge && !SystemInformation.HighContrast) SetClientStyle(Handle, style & ~ClientEdge);
    }

    private void Detach(object? sender, EventArgs e) => ReleaseHandle();

    protected override void WndProc(ref Message message)
    {
        const int activateChild = 0x222, cycleChild = 0x224;
        if (message.Msg is activateChild or cycleChild &&
            Client.FindForm() is RibbonForm { HasWindowBackdrop: true, ActiveMdiChild: { WindowState: FormWindowState.Maximized } previous } host)
        {
            base.WndProc(ref message);
            // Native MDI transfers maximization after restoring the old child.
            // Its layered controls have their own drawing surfaces, so finish
            // their paint explicitly after the resize settles.
            if (host.ActiveMdiChild is { IsHandleCreated: true, Visible: true, WindowState: FormWindowState.Maximized } active &&
                !ReferenceEquals(active, previous))
                RepaintLayeredContent(active);
            return;
        }
        if (message.Msg == StyleChanging && unchecked((int)message.WParam) == ExtendedStyle && !SystemInformation.HighContrast)
        {
            // DefMDIClientProc can reapply the sunken edge as children restore.
            int proposed = Marshal.ReadInt32(message.LParam, sizeof(int));
            Marshal.WriteInt32(message.LParam, sizeof(int), proposed & ~ClientEdge);
        }
        base.WndProc(ref message);
    }

    private static void RepaintLayeredContent(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (!child.IsHandleCreated || !child.Visible) continue;
            if (RibbonDrawingHold.HasOpacity(child.Handle)) RibbonDrawingHold.Repaint(child.Handle);
            RepaintLayeredContent(child);
        }
    }

    public void Dispose()
    {
        Client.HandleCreated -= Attach;
        Client.HandleDestroyed -= Detach;
        nint handle = Handle;
        ReleaseHandle();
        if (Client.IsDisposed || Client.Disposing) return;
        if (handle != 0 && _hadEdge) SetClientStyle(handle, GetWindowLong(handle, ExtendedStyle) | ClientEdge);
        if (Client.BackColor == _workspaceColor) Client.BackColor = _originalColor;
    }

    private static void SetClientStyle(nint window, int style)
    {
        SetWindowLong(window, ExtendedStyle, style);
        SetWindowPos(window, 0, 0, 0, 0, 0, 0x37); // FRAMECHANGED | NOACTIVATE | NOMOVE | NOSIZE | NOZORDER
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(nint window, int index, int value);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);
}
