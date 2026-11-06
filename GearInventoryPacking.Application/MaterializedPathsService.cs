using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Helpers;

namespace GearInventoryPacking.Application
{
    public class MaterializedPathsService(IUnitOfWorkFactory unitOfWorkFactory) : IMaterializedPathsService
    {
        public async Task UpdateDescendantPathsAsync(IInventoryRepository repository, string oldPrefix, string newPrefix, bool isDefaultPath, int? newLocationId, int rootMovedId)
        {
            var affectedContainers = await repository.GetContainerDescendantsWithTrackingByPathAsync(oldPrefix, isDefaultPath).ConfigureAwait(false);
            var affectedItems = await repository.GetItemDescendantsWithTrackingByPathAsync(oldPrefix, isDefaultPath).ConfigureAwait(false);

            var subContainers = affectedContainers.Where(c => c.Id != rootMovedId).ToList();

            foreach (var c in subContainers)
            {
                if (isDefaultPath)
                {
                    c.DefaultPath = MaterializedPath.Rebase(c.DefaultPath, oldPrefix, newPrefix);
                    c.DefaultStorageLocationId = newLocationId;
                }
                else
                {
                    c.CurrentPath = MaterializedPath.Rebase(c.CurrentPath, oldPrefix, newPrefix);
                    c.CurrentStorageLocationId = newLocationId;
                }
            }

            foreach (var i in affectedItems)
            {
                if (isDefaultPath)
                {
                    i.DefaultPath = MaterializedPath.Rebase(i.DefaultPath, oldPrefix, newPrefix);
                    i.DefaultStorageLocationId = newLocationId;
                }
                else
                {
                    i.CurrentPath = MaterializedPath.Rebase(i.CurrentPath, oldPrefix, newPrefix);
                    i.CurrentStorageLocationId = newLocationId;
                }
            }

            if (subContainers.Count != 0) await repository.UpdateContainersRangeAsync(subContainers).ConfigureAwait(false);
            if (affectedItems.Count != 0) await repository.UpdateItemsRangeAsync(affectedItems).ConfigureAwait(false);
        }

        public async Task<StorageContainer> GetContainerOrThrowAsync(IInventoryRepository repository, int containerId)
        {
            return await repository.GetContainerByIdAsync(containerId).ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Container {containerId} not found.");
        }

        public async Task<(string Path, int? LocationId)> GetContainerHomeAsync(IInventoryRepository repository, int containerId, bool isDefaultPath)
        {
            var container = await GetContainerOrThrowAsync(repository, containerId).ConfigureAwait(false);

            return isDefaultPath
                ? (container.DefaultPath, container.DefaultStorageLocationId)
                : (container.CurrentPath, container.CurrentStorageLocationId);
        }

        public async Task<List<PathNode>> GetReadablePathNodesAsync(int? locationId, string? pathString, int entityId, bool excludeSelf = false)
        {
            if (pathString == null) throw new ArgumentNullException(nameof(pathString));

            var containerIds = GetIdsFromPathString(pathString).ToList();

            string? locationName;
            Dictionary<int, string> containerLookup;

            await using (var unitOfWork = unitOfWorkFactory.Create())
            {
                locationName = await unitOfWork.Repository.GetLocationNameByIdAsync(locationId);
                containerLookup = await unitOfWork.Repository.GetContainerNamesByIdsAsync(containerIds);
            }

            return BuildPathNodes(locationId, locationName, pathString, containerLookup, excludeSelf ? entityId : null);
        }

        public string BuildReadablePath(string? path, int? locationId, string? locationName, Dictionary<int, string> containerLookup, int? excludeId = null)
        {
            var nodes = BuildPathNodes(locationId, locationName, path, containerLookup, excludeId);
            return string.Join(" > ", nodes.Select(n => n.Name));
        }

        public async Task<Dictionary<int, string>> GetLocationNamesLookupAsync(IEnumerable<int> ids)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository.GetLocationNamesByIdsAsync(ids);
        }

        public async Task<Dictionary<int, string>> GetContainerNamesLookupAsync(IEnumerable<int> ids)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository.GetContainerNamesByIdsAsync(ids);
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

        private List<PathNode> BuildPathNodes(int? locationId, string? locationName, string? path, Dictionary<int, string> containerLookup, int? excludeId = null)
        {
            var nodes = new List<PathNode>();

            if (string.IsNullOrWhiteSpace(locationName))
                nodes.Add(new PathNode(null, "Unknown Location", InventoryContentType.Unknown));
            else
                nodes.Add(new PathNode(locationId, locationName, InventoryContentType.Location));

            if (!string.IsNullOrEmpty(path))
            {
                var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
                foreach (var part in parts)
                {
                    if (int.TryParse(part, out var id) && id != excludeId)
                    {
                        if (containerLookup.TryGetValue(id, out var containerName))
                            nodes.Add(new PathNode(id, containerName, InventoryContentType.Container));
                    }
                }
            }

            if (nodes.Count > 0)
            {
                nodes.Last().IsLast = true;
                nodes.First().IsFirst = true;
            }

            return nodes;
        }
    }
}
