using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using System.ComponentModel;

namespace GearInventoryPacking.Application.DTOFactories
{
    public static class StorageContentFactory
    {
        public static StorageContentDTO Create(StorageContainer container, string? locationPath = null)
        {
            if (container == null) throw new ArgumentNullException(nameof(container));

            return new StorageContentDTO
            {
                Id = container.Id,
                Name = container.Name ?? "Unnamed Container",
                Subtitle = container.Description ?? string.Empty,
                LocationPath = locationPath ?? string.Empty,
                IconDisplay = "📦",
                ContentType = InventoryContentType.Container,
                DefaultContainer = container.DefaultParentContainerId,
                DefaultLocation = container.DefaultStorageLocationId
            };
        }

        public static StorageContentDTO Create(Item item, string? locationPath = null)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));

            return new StorageContentDTO
            {
                Id = item.Id,
                Name = item.Name ?? "Unnamed Item",
                Subtitle = item.Description ?? string.Empty,
                LocationPath = locationPath ?? string.Empty,
                IconDisplay = "🛠️",
                ContentType = InventoryContentType.Item,
                DefaultContainer = item.DefaultContainerId,
                DefaultLocation = item.DefaultStorageLocationId
            };
        }
    }
}