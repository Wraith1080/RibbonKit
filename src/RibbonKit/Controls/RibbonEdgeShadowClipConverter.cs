using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace RibbonKit.Controls;

internal sealed class RibbonEdgeShadowClipConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values[0] is not double width || values[1] is not double height || width <= 0 || height <= 0
            || values[2] is not DropShadowEffect shadow)
            return Geometry.Empty;

        // Only the downward halo is visible. Keep the caster and any side paint clipped.
        double halo = shadow.BlurRadius + Math.Abs(shadow.ShadowDepth) + 1;
        var clip = new RectangleGeometry(new Rect(0, height, width, halo));
        clip.Freeze();
        return clip;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
