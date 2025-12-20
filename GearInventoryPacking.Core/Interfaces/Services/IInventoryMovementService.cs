using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Core.Interfaces
{
    public interface IInventoryMovementService
    {
        Task MoveContentAsync(int id, InventoryContentType contentType, int? targetParentId, int? targetLocationId);
    }
}