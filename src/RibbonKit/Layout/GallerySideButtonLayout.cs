using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RibbonKit.Layout;

// The hit rows in SideButtonHost are equal thirds (or one full row in Touch).
// Round the visible edges in strip coordinates, since the middle row can start
// at a fractional pixel and a 2-DIP inset can land exactly on a half pixel.
internal sealed class GallerySideButtonLayout : Decorator
{
    protected override Size ArrangeOverride(Size size)
    {
        if (Child is null || TemplatedParent is not UIElement button) return base.ArrangeOverride(size);

        var dpi = VisualTreeHelper.GetDpi(this);
        double leading = Math.Round(dpi.DpiScaleX);
        double trailing = Math.Round(2 * dpi.DpiScaleX, MidpointRounding.AwayFromZero);
        double edge = Math.Round(2 * dpi.DpiScaleY, MidpointRounding.AwayFromZero);
        double row = size.Height * dpi.DpiScaleY;
        double height = Math.Round(row) - edge;
        double top = Grid.GetRow(button) switch
        {
            0 => edge,
            1 => Math.Round((3 * row - height) / 2) - row,
            _ => row - height - edge
        };
        if (Grid.GetRowSpan(button) == 3) height -= edge;

        Child.Arrange(new Rect(leading / dpi.DpiScaleX, top / dpi.DpiScaleY,
            Math.Max(0, size.Width - (leading + trailing) / dpi.DpiScaleX),
            Math.Max(0, height / dpi.DpiScaleY)));
        return size;
    }

    // Keep the entire row clickable, including the space around the face.
    protected override void OnRender(DrawingContext dc) =>
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
}
