using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.Application.DTOFactories
{
    public static class StorageContentFactory
    {
        public static StorageContentDTO Create(StorageContainer container, string? locationPath = null)
        {
            if (container == null) throw new ArgumentNullException(nameof(container));

            var tags = new ObservableCollection<TagDTO>(container.ContainerTags.Select(ct => new TagDTO
            {
                Id = ct.Tag.Id,
                Name = ct.Tag.Name,
                ColorHex = ct.Tag.ColorHex,
            }));

            return new StorageContentDTO
            {
                Id = container.Id,
                Name = container.Name ?? "Unnamed Container",
                Subtitle = container.Description ?? string.Empty,
                LocationPath = locationPath ?? string.Empty,
                IconDisplay = "📦",
                ContentType = InventoryContentType.Container,
                DefaultContainer = container.DefaultParentContainerId,
                DefaultLocation = container.DefaultStorageLocationId,
                Tags = tags
            };
        }

        public static StorageContentDTO Create(Item item, string? locationPath = null)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));

            var tags = new ObservableCollection<TagDTO>(item.ItemTags.Select(it => new TagDTO
            {
                Id = it.Tag.Id,
                Name = it.Tag.Name,
                ColorHex = it.Tag.ColorHex,
            }));

            return new StorageContentDTO
            {
                Id = item.Id,
                Name = item.Name ?? "Unnamed Item",
                Subtitle = item.Description ?? string.Empty,
                LocationPath = locationPath ?? string.Empty,
                IconDisplay = "🛠️",
                ContentType = InventoryContentType.Item,
                DefaultContainer = item.DefaultContainerId,
                DefaultLocation = item.DefaultStorageLocationId,
                Tags = tags
            };
        }
    }
}