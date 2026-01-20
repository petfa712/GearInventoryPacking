using System.Globalization;

namespace GearInventoryPacking.UI.Converters;
public class LocationColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isInCorrectLocation = value is true;

        var resources = App.Current?.Resources;
        if (resources == null) return false;

        return isInCorrectLocation
            ? resources["TextPrimaryColor"]
            : resources["DangerColor"];
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }

}