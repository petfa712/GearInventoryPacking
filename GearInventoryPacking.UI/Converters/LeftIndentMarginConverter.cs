using System.Globalization;

namespace GearInventoryPacking.UI.Converters
{
    public class LeftIndentMarginConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var indentWidth = value is double width ? width : 0;
            return new Thickness(indentWidth, 0, 0, 0);
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
