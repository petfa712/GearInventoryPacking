using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IInventoryMovementService
    {
        Task MoveContentAsync(int id, InventoryContentType contentType, int? targetParentId, int? targetLocationId);
        Task MoveContentInBulkAsync(List<StorageContentDTO> content, int? targetParentId, int? targetLocationId);
    }
}