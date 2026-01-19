using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Core.Interfaces.Services;

public interface ISharedInventoryService
{
    Task<List<StorageContentDTO>> GetAllGlobalInventoryAsync();
    Task<List<StorageContentDTO>> GetAllStorageContent(int parentId, InventoryContentType parentType);
}