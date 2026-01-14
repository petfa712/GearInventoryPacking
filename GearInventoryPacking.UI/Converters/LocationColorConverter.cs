using GearInventoryPacking.UI;
using System.Globalization;

namespace GearInventoryPacking.UI.Converters;
public class LocationColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isInCorrectLocation = (bool)value;
        return isInCorrectLocation
            ? App.Current.Resources["TextPrimaryColor"]
            : App.Current.Resources["DangerColor"];
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }

}