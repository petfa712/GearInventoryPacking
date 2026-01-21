using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;

namespace GearInventoryPacking.Application.DTOFactories
{
    public class TagFactory
    {
        public static TagDTO Create(Tag tag)
        {
            return new TagDTO
            {
                Name = tag.Name,
                Id = tag.Id,
                ColorHex = tag.ColorHex,
                TextColorHex = GetContrastTextColor(tag.ColorHex)
            };
        }

        public static TagDTO GenerateNew(string name, string colorHex)
        {
            return new TagDTO
            {
                Name = name,
                ColorHex = colorHex,
                TextColorHex = GetContrastTextColor(colorHex)
            };
        }

        public static string GetContrastTextColor(string hexColor)
        {
            if (string.IsNullOrWhiteSpace(hexColor)) return "#DEFFFFFF";

            ReadOnlySpan<char> span = hexColor.AsSpan();
            if (span.StartsWith("#")) span = span[1..];

            if (span.Length == 8) span = span[2..];
            if (span.Length != 6) return "#DEFFFFFF";

            int r = int.Parse(span[0..2], System.Globalization.NumberStyles.HexNumber);
            int g = int.Parse(span[2..4], System.Globalization.NumberStyles.HexNumber);
            int b = int.Parse(span[4..6], System.Globalization.NumberStyles.HexNumber);

            double luminance = (0.299 * r + 0.587 * g + 0.114 * b) / 255;

            return luminance > 0.6 ? "#212121" : "#DEFFFFFF";
        }

    }
}
