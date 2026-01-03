using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IStorageContainerService
    {
        Task DeleteContainerAsync(int containerId);
        IEnumerable<StorageContentDTO> GetContentVisibleInContainer(StorageContainer container);
        Task<IEnumerable<StorageContentDTO>> GetContentMissingFromContainerAsync(StorageContainer container);
        Task<List<StorageContainer>> GetContainerListAsync();
        Task<StorageContainer> GetStorageContainerByIdAsync(int id);
        bool DoesContainerHaveContent(StorageContainer container);

        Task<bool> IsContainerNameDuplicateAsync(string name, int id);
        Task<StorageContainer> GetContainerWithContentAsync(int id);
        Task MoveContainerAsync(int containerId, int? newParentContainerId, int? newStorageLocationId);
        Task<List<StorageContainer>> GetFreshContainerListAsync();
        Task<string> GetReadableDefaultPathAsync(StorageContainer container);
        Task<string> GetReadableCurrentPathAsync(StorageContainer container);
        Task<List<TagDTO>> GetAllTagsAsync();
        Task<StorageContainer> SaveOrUpdateContainerAsync(StorageContainer container, IEnumerable<TagDTO> tags);
    }
}
