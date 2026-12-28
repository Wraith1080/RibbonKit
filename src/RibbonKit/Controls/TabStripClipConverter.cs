using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace RibbonKit.Controls;

internal sealed class TabStripClipConverter : IMultiValueConverter
{
    public object? Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values[0] is not double width || values[1] is not double height)
            return null;

        // The arrows overlay the viewport. Exclude their slots from paint and hit testing
        // without changing the measured width that determines whether they are needed.
        double left = values[2] is true && values[3] is double leftWidth && values[4] is Thickness leftMargin
            ? leftWidth + leftMargin.Left : 0;
        double right = values[5] is true && values[6] is double rightWidth && values[7] is Thickness rightMargin
            ? rightWidth + rightMargin.Right : 0;
        if (left == 0 && right == 0) return null;
        var clip = new RectangleGeometry(new Rect(left, 0, Math.Max(0, width - left - right), height));
        clip.Freeze();
        return clip;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
