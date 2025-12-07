using System.Globalization;

namespace GearInventoryPacking.UI.Converters
{
    public class BoolColorConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not bool isSelected)
                return Colors.Gray;

            if (parameter?.ToString() == "Inverted")
            {
                isSelected = !isSelected;
            }

            var isDark = App.Current?.RequestedTheme == AppTheme.Dark;

            if (isSelected)
            {
                return isDark ? Colors.White : Colors.Black;
            }
            else
            {
                return Colors.Gray;
            }
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}