using System.Globalization;
using Microsoft.Maui.Controls;

namespace GearInventoryPacking.UI.Converters
{
    public class StringHasContentConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            // If the value is null, treat it as no content (FALSE) and return safely.
            if (value == null)
                return false;

            // Returns TRUE if the string is NOT null and NOT empty
            return !string.IsNullOrWhiteSpace(value as string);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}