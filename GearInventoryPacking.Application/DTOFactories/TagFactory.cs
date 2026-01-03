using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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

    }
}
