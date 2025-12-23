using System.ComponentModel;
using System.Globalization;
using System.Reflection;

namespace GearInventoryPacking.UI.Converters
{
    public class EnumDescriptionConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return Convert(value);
        }

        public static object? Convert(object? value)
        {
            if (value == null) return null;

            Type type = value.GetType();

            if (!type.IsEnum) return value.ToString();

            string? name = value.ToString();
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            FieldInfo? field = type.GetField(name);
            if (field != null)
            {
                if (Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute)) is DescriptionAttribute attr)
                {
                    return attr.Description;
                }
            }

            return name;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}