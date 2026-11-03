using GearInventoryPacking.Core.Extensions;
using System.Globalization;

namespace GearInventoryPacking.UI.Converters
{
    public class EnumDescriptionConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is Enum enumValue ? enumValue.GetDescription() : value?.ToString();
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}