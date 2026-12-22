using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Helpers;

namespace GearInventoryPacking.Presentation.Packing
{
    // Where a trip's inventory sits, as the full path to walk to: "Garage > Shelf > Blue tote".
    public class InventoryPlaceNames(IMaterializedPathsService pathsService, Dictionary<int, string> locationNames, Dictionary<int, string> containerNames)
    {
        public static async Task<InventoryPlaceNames> ForListAsync(IMaterializedPathsService pathsService, IEnumerable<StorageLocation> locations, PackingList list)
        {
            var itemPaths = list.Entries
                .Select(entry => entry.InventoryItem)
                .OfType<Item>()
                .SelectMany(item => new[] { item.CurrentPath, item.DefaultPath });
            var bagPaths = list.Containers
                .Select(bag => bag.StorageContainer)
                .OfType<StorageContainer>()
                .SelectMany(container => new[] { container.CurrentPath, container.DefaultPath });

            var containerIds = itemPaths.Concat(bagPaths).SelectMany(pathsService.GetIdsFromPathString).Distinct();
            var containerNames = await pathsService.GetContainerNamesLookupAsync(containerIds);
            var locationNames = locations.ToDictionary(location => location.Id, location => location.Name);

            return new InventoryPlaceNames(pathsService, locationNames, containerNames);
        }

        public string CurrentPlaceOf(Item? item)
            => item == null ? UserMessages.Packing.UnplacedGroupName : PlaceAt(item.CurrentStorageLocationId, item.CurrentPath, null);

        public string HomePlaceOf(Item? item)
            => item == null ? UserMessages.Packing.UnplacedGroupName : PlaceAt(item.DefaultStorageLocationId, item.DefaultPath, null);

        // A container's own path ends in its own id, which isn't part of where it lives.
        public string HomePlaceOf(StorageContainer? container)
            => container == null ? UserMessages.Packing.UnplacedGroupName : PlaceAt(container.DefaultStorageLocationId, container.DefaultPath, container.Id);

        private string PlaceAt(int? locationId, string path, int? ownContainerId)
        {
            if (locationId is not int id || !locationNames.TryGetValue(id, out var locationName))
                return UserMessages.Packing.UnplacedGroupName;

            return pathsService.BuildReadablePath(path, id, locationName, containerNames, ownContainerId);
        }
    }
}
