
namespace GearInventoryPacking.Core.Interfaces
{
    public interface IMaterializedPathsService
    {
        Task<string> ConstructPathStringAsync(int entityId, int? parentId);
        Task<string> GetReadablePathAsync(int? locationId, string? pathString, int entityId);
        Task UpdateDescendantPathsAsync(string oldPrefix, string newPrefix, int? newLocationId, int rootMovedId);
    }
}