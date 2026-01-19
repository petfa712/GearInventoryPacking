using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Core.Interfaces.Repos;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class MaterializedPathsService(IInventoryRepository repository, ILogger<MaterializedPathsService> logger) : IMaterializedPathsService
    {
        private readonly IInventoryRepository repository = repository;
        private readonly ILogger<MaterializedPathsService> logger = logger;

        public async Task UpdateDescendantPathsAsync(string oldPrefix, string newPrefix, int? newLocationId, int rootMovedId)
        {
            var affectedContainers = await repository.GetContainerDescendantsWithTrackingByPathAsync(oldPrefix, false).ConfigureAwait(false);
            var affectedItems = await repository.GetItemDescendantsWithTrackingByPathAsync(oldPrefix, false).ConfigureAwait(false);

            var subContainers = affectedContainers.Where(c => c.Id != rootMovedId).ToList();

            foreach (var c in subContainers)
            {
                c.CurrentPath = string.Concat(newPrefix, c.CurrentPath.AsSpan(oldPrefix.Length));
                c.CurrentStorageLocationId = newLocationId;
            }

            foreach (var i in affectedItems)
            {
                i.CurrentPath = string.Concat(newPrefix, i.CurrentPath.AsSpan(oldPrefix.Length));
                i.CurrentStorageLocationId = newLocationId;
            }

            if (subContainers.Count != 0) await repository.UpdateContainersRangeAsync(subContainers).ConfigureAwait(false);
            if (affectedItems.Count != 0) await repository.UpdateItemsRangeAsync(affectedItems).ConfigureAwait(false);
        }

        public async Task<string> GetReadablePathAsync(int? locationId, string? pathString, int entityId)
        {
            var breadcrumbs = new List<string>();

            var locationName = await GetLocationNameAsync(locationId).ConfigureAwait(false);
            breadcrumbs.Add(locationName);

            if (!string.IsNullOrEmpty(pathString))
            {
                var parentNames = await GetOrderedContainerNamesAsync(pathString, entityId).ConfigureAwait(false);
                breadcrumbs.AddRange(parentNames);
            }

            return string.Join(" › ", breadcrumbs);
        }

        private async Task<string> GetLocationNameAsync(int? locationId)
        {
            if (!locationId.HasValue) return "Unknown Location";

            var location = await repository.GetStorageLocationLightByIdAsync(locationId.Value).ConfigureAwait(false);
            return location?.Name ?? "Unknown Location";
        }

        private async Task<List<string>> GetOrderedContainerNamesAsync(string pathString, int entityId)
        {
            var ids = ParsePathToIds(pathString).ToList();

            if(ids.Last() == entityId)
            {
                ids.RemoveAt(ids.Count - 1);
            }

            if (ids.Count == 0) return [];

            var containers = await repository.GetContainersByIdsAsync(ids).ConfigureAwait(false);

            return ids
                .Select(id => containers.FirstOrDefault(c => c.Id == id)?.Name)
                .Where(name => !string.IsNullOrEmpty(name))
                .Cast<string>()
                .ToList();
        }

#pragma warning disable CA1822 // Mark members as static
        private List<int> ParsePathToIds(string pathString)
#pragma warning restore CA1822 // Mark members as static
        {
            if (string.IsNullOrEmpty(pathString)) return [];

            return pathString
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s, out var id) ? id : (int?)null)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .ToList();
        }
    }
}