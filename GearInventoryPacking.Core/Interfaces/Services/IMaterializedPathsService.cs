

using GearInventoryPacking.Core.Domain;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IMaterializedPathsService
    {
        string BuildReadablePath(string? path, int? locationId, string? locationName, Dictionary<int, string> containerLookup, int? excludeId = null);
        Task<Dictionary<int, string>> GetContainerNamesLookupAsync(IEnumerable<int> ids);
        IEnumerable<int> GetIdsFromPathString(string path);
        Task<Dictionary<int, string>> GetLocationNamesLookupAsync(IEnumerable<int> ids);
        Task<List<PathNode>> GetReadablePathNodesAsync(int? locationId, string? pathString, int entityId, bool excludeSelf = false);
        Task UpdateDescendantPathsAsync(string oldPrefix, string newPrefix, int? newLocationId, int rootMovedId);
    }
}