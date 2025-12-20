using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using System.ComponentModel;

namespace GearInventoryPacking.Application.DTOFactories
{
    public static class StorageContentFactory
    {
        public static StorageContentDTO Create(StorageContainer container)
        {
            if (container == null) throw new ArgumentNullException(nameof(container));

            return new StorageContentDTO
            {
                Id = container.Id,
                Name = container.Name ?? "Unnamed Container",
                Subtitle = container.Description ?? string.Empty,
                LocationPath = container.CurrentStorageLocation?.Name ?? string.Empty,
                IconDisplay = "📦",
                IsContainer = true
            };
        }

        public static StorageContentDTO Create(Item item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));

            return new StorageContentDTO
            {
                Id = item.Id,
                Name = item.Name ?? "Unnamed Item",
                Subtitle = item.Description ?? string.Empty,
                LocationPath = item.CurrentStorageLocation?.Name ?? string.Empty,
                IconDisplay = "🛠️",
                IsContainer = false,
            };
        }
    }
}