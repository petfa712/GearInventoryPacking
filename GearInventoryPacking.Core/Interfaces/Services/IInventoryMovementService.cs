using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IInventoryMovementService
    {
        Task MoveContentAsync(int id, InventoryContentType contentType, int? targetParentId, int? targetLocationId);
    }
}