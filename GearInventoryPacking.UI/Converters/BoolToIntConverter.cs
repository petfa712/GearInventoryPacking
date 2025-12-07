using System.Globalization;

namespace GearInventoryPacking.UI.Converters
{
    public class BoolToIntConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            // If True (Missing Tab is active), return Column 1. 
            // If False (Contents Tab is active), return Column 0.
            if (value is bool b && b)
                return 1;
            return 0;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            // Optional: If you needed two-way binding, you'd implement this logic:
            //return (int)value == 1;
            throw new NotImplementedException();
        }
    }
}