namespace RibbonKit.WinForms;

// Native editors paint their own client pixels. Clip only the outer window
// corners so those pixels can keep their opaque backing over material.
internal sealed class RibbonContentEditorShape(Control control)
{
    private Region? _ownedRegion;
    private Size _size;
    private int _radius;

    internal int Radius => ReferenceEquals(control.Region, _ownedRegion) ? _radius : 0;

    internal void Update(int radius)
    {
        if (control.IsDisposed || control.Disposing) return;
        var current = control.Region;
        if (current is not null && !ReferenceEquals(current, _ownedRegion))
        {
            // An application-supplied clip takes precedence.
            _ownedRegion = null;
            _radius = 0;
            return;
        }

        var size = control.Size;
        // Docking can briefly give an editor negative bounds when padding exceeds the page size.
        int maxRadius = Math.Max(0, Math.Min(size.Width, size.Height) / 2);
        radius = Math.Clamp(radius, 0, maxRadius);
        if (size == _size && radius == _radius && ReferenceEquals(current, _ownedRegion)) return;
        _size = size;
        _radius = radius;
        var next = radius > 0 ? RoundedPainter.CreateWindowRegion(size, radius) : null;
        _ownedRegion = next;
        if (!ReferenceEquals(current, next)) control.Region = next;
    }
}
