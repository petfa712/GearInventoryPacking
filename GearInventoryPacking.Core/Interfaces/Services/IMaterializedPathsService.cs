using GearInventoryPacking.Core.Domain;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces.Repos;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IMaterializedPathsService
    {
        string BuildReadablePath(string? path, int? locationId, string? locationName, Dictionary<int, string> containerLookup, int? excludeId = null);
        Task<Dictionary<int, string>> GetContainerNamesLookupAsync(IEnumerable<int> ids);
        IEnumerable<int> GetIdsFromPathString(string path);
        Task<Dictionary<int, string>> GetLocationNamesLookupAsync(IEnumerable<int> ids);
        Task<List<PathNode>> GetReadablePathNodesAsync(int? locationId, string? pathString, int entityId, bool excludeSelf = false);
        Task<StorageContainer> GetContainerOrThrowAsync(IInventoryRepository repository, int containerId);
        Task<(string Path, int? LocationId)> GetContainerHomeAsync(IInventoryRepository repository, int containerId, bool isDefaultPath);
        Task UpdateDescendantPathsAsync(IInventoryRepository repository, string oldPrefix, string newPrefix, bool isDefaultPath, int? newLocationId, int rootMovedId);
    }
}
