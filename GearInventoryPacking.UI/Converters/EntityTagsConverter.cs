using System.Globalization;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.UI.Converters
{
    public class EntityTagsConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is ICollection<ContainerTag> containerTags)
            {
                return containerTags.Select(ct => new TagDTO
                {
                    Name = ct.Tag.Name,
                    ColorHex = ct.Tag.ColorHex
                }).ToList();
            }

            if (value is ICollection<ItemTag> itemTags)
            {
                return itemTags.Select(it => new TagDTO
                {
                    Name = it.Tag.Name,
                    ColorHex = it.Tag.ColorHex
                }).ToList();
            }

            return null;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}