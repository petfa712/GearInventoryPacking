
namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IMaterializedPathsService
    {
        Task<string> GetReadablePathAsync(int? locationId, string? pathString, int entityId);
        Task UpdateDescendantPathsAsync(string oldPrefix, string newPrefix, int? newLocationId, int rootMovedId);
    }
}