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

        public async Task<string> GetReadablePathAsync(int? locationId, string? pathString, int entityId, bool excludeSelf = false)
        {
            if(string.IsNullOrEmpty(pathString)) throw new ArgumentNullException(nameof(pathString));

            var containerIds = GetIdsFromPathString(pathString);

            var locationTask = repository.GetLocationNameByIdAsync(locationId);
            var containerTask = GetContainerNamesLookupAsync(containerIds);

            await Task.WhenAll(locationTask, containerTask);

            var locationName = await locationTask;
            var containerLookup = await containerTask;

            
            return BuildReadablePath(pathString, locationName, containerLookup, excludeSelf ? entityId : null);
        }

        public string BuildReadablePath(string? path, string? locationName, Dictionary<int, string> containerLookup, int? excludeId = null)
        {
            var segments = new List<string>();

            if (string.IsNullOrWhiteSpace(locationName))
            {
                segments.Add("Unknown Location");
            }
            else { 
                segments.Add(locationName);
            }

            if (!string.IsNullOrEmpty(path))
            {
                var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
                foreach (var part in parts)
                {
                    if (int.TryParse(part, out var id))
                    {
                        if (excludeId.HasValue && id == excludeId.Value) continue;

                        if (containerLookup.TryGetValue(id, out var containerName))
                        {
                            segments.Add(containerName);
                        }
                    }
                }
            }

            return string.Join(" > ", segments);
        }

        public async Task<Dictionary<int, string>> GetLocationNamesLookupAsync(IEnumerable<int> ids)
        {
            return await repository.GetLocationNamesByIdsAsync(ids);
        }

        public async Task<Dictionary<int, string>> GetContainerNamesLookupAsync(IEnumerable<int> ids)
        {
            return await repository.GetContainerNamesByIdsAsync(ids);
        }

        public IEnumerable<int> GetIdsFromPathString(string? path)
        {
            if (string.IsNullOrEmpty(path)) yield break;

            var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                if (int.TryParse(part, out var id)) yield return id;
            }
        }
    }
}