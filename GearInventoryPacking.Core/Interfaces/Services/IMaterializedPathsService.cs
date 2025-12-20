
namespace GearInventoryPacking.Core.Interfaces
{
    public interface IMaterializedPathsService
    {
        Task<string> GetReadablePathAsync(int? locationId, string? pathString, int entityId);
    }
}