using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class MaterializedPathsService : IMaterializedPathsService
    {
        private readonly IInventoryRepository repository;
        private readonly ILogger<MaterializedPathsService> logger;

        public MaterializedPathsService(IInventoryRepository repository, ILogger<MaterializedPathsService> logger)
        {
            this.repository = repository;
            this.logger = logger;
        }

        public async Task<string> ConstructPathStringAsync(int entityId, int? parentId)
        {
            if (!parentId.HasValue) return $"/{entityId}/";

            var parent = await repository.GetContainerByIdAsync(parentId.Value).ConfigureAwait(false);
            if (parent == null) throw new InvalidOperationException("Parent container not found.");

            return $"{parent.CurrentPath}{entityId}/";
        }

        public async Task UpdateDescendantPathsAsync(string oldPrefix, string newPrefix, int? newLocationId, int rootMovedId)
        {
            var affectedContainers = await repository.GetContainerDescendantsWithTrackingByPathAsync(oldPrefix, false).ConfigureAwait(false);
            var affectedItems = await repository.GetItemDescendantsWithTrackingByPathAsync(oldPrefix, false).ConfigureAwait(false);

            // Exclude the root container we just moved manually
            var subContainers = affectedContainers.Where(c => c.Id != rootMovedId).ToList();

            foreach (var c in subContainers)
            {
                c.CurrentPath = newPrefix + c.CurrentPath.Substring(oldPrefix.Length);
                c.CurrentStorageLocationId = newLocationId;
            }

            foreach (var i in affectedItems)
            {
                i.CurrentPath = newPrefix + i.CurrentPath.Substring(oldPrefix.Length);
                i.CurrentStorageLocationId = newLocationId;
            }

            if (subContainers.Any()) await repository.UpdateContainersRangeAsync(subContainers).ConfigureAwait(false);
            if (affectedItems.Any()) await repository.UpdateItemsRangeAsync(affectedItems).ConfigureAwait(false);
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

            if (!ids.Any()) return new List<string>();

            var containers = await repository.GetContainersByIdsAsync(ids).ConfigureAwait(false);

            return ids
                .Select(id => containers.FirstOrDefault(c => c.Id == id)?.Name)
                .Where(name => !string.IsNullOrEmpty(name))
                .Cast<string>()
                .ToList();
        }

        private List<int> ParsePathToIds(string pathString)
        {
            if (string.IsNullOrEmpty(pathString)) return new List<int>();

            return pathString
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s, out var id) ? id : (int?)null)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .ToList();
        }
    }
}