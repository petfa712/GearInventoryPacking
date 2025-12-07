using System.Globalization;

namespace GearInventoryPacking.UI.Converters
{
    public class BoolColorConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            // 1. Safe cast (handles null or wrong type gracefully)
            if (value is not bool isSelected)
                return Colors.Gray;

            // 2. Safe parameter check
            if (parameter?.ToString() == "Inverted")
            {
                isSelected = !isSelected;
            }

            // 3. Theme Logic
            bool isDark = false;
            try
            {
                // Wrap in try-catch because accessing Application.Current.RequestedTheme 
                // can throw InvalidOperationException on Windows if called too early during startup.
                isDark = App.Current?.RequestedTheme == AppTheme.Dark;
            }
            catch
            {
                // Fallback to Light theme default if platform isn't ready
                isDark = false;
            }

            if (isSelected)
            {
                // Active: White (Dark Mode) or Black (Light Mode)
                return isDark ? Colors.White : Colors.Black;
            }
            else
            {
                // Inactive: Gray
                return Colors.Gray;
            }
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}