using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.Application.DTOFactories
{
    public static class StorageContentFactory
    {
        public static StorageContentDTO Create(StorageContainer container, string? currentPath = null, string? defaultPath = null)
        {
            ArgumentNullException.ThrowIfNull(container);

            var tags = new ObservableCollection<TagDTO>(container.ContainerTags.Select(ct => TagFactory.Create(ct.Tag)));

            return new StorageContentDTO
            {
                Id = container.Id,
                Name = container.Name ?? "Unnamed Container",
                Subtitle = container.Description ?? string.Empty,
                CurrentPath = currentPath ?? string.Empty,
                DefaultPath = defaultPath ?? string.Empty,
                RawDefaultPath = container.DefaultPath ?? string.Empty,
                IconDisplay = "📦",
                ContentType = InventoryContentType.Container,
                DefaultContainerId = container.DefaultParentContainerId,
                DefaultLocationId = container.DefaultStorageLocationId,
                CurrentContainerId = container.CurrentParentContainerId,
                CurrentLocationId = container.CurrentStorageLocationId,
                CurrentLocationName = container.CurrentStorageLocation?.Name ?? string.Empty,
                Tags = tags
            };
        }

        public static StorageContentDTO Create(Item item, string? currentPath = null, string? defaultPath = null)
        {
            ArgumentNullException.ThrowIfNull(item);

            var tags = new ObservableCollection<TagDTO>(item.ItemTags.Select(it => TagFactory.Create(it.Tag)));

            return new StorageContentDTO
            {
                Id = item.Id,
                Name = item.Name ?? "Unnamed Item",
                Subtitle = item.Description ?? string.Empty,
                CurrentPath = currentPath ?? string.Empty,
                DefaultPath = defaultPath ?? string.Empty,
                RawDefaultPath = item.DefaultPath ?? string.Empty,
                IconDisplay = "🥾",//"🧭",
                ContentType = InventoryContentType.Item,
                DefaultContainerId = item.DefaultContainerId,
                DefaultLocationId = item.DefaultStorageLocationId,
                CurrentContainerId = item.CurrentContainerId,
                CurrentLocationId = item.CurrentStorageLocationId,
                CurrentLocationName = item.CurrentStorageLocation?.Name ?? string.Empty,
                Tags = tags
            };
        }

        public static StorageContentDTO Create(StorageLocation location)
        {
            ArgumentNullException.ThrowIfNull(location);

            return new StorageContentDTO
            {
                Id = location.Id,
                Name = location.Name ?? "Unnamed location",
                Subtitle = location.Description ?? string.Empty,
                IconDisplay = "📍",
                ContentType = InventoryContentType.Location,
                Tags = []
            };
        }
    }
}