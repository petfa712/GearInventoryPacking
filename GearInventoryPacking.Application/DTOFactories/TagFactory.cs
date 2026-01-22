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
            };
        }

        public static TagDTO GenerateNew(string name, string colorHex)
        {
            return new TagDTO
            {
                Name = name,
                ColorHex = colorHex
            };
        }
    }
}
