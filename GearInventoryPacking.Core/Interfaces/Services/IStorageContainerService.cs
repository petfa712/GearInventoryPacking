using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain;
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IStorageContainerService
    {
        Task DeleteContainerAsync(int containerId);
        Task<IEnumerable<StorageContentDTO>> GetContentMissingFromContainerAsync(StorageContainer container);
        Task<List<StorageContainer>> GetContainerListAsync();
        Task<StorageContainer> GetStorageContainerByIdAsync(int id);
        Task<bool> IsContainerNameDuplicateAsync(string name, int id);
        Task<StorageContainer> GetContainerWithContentAsync(int id);
        Task<List<StorageContainer>> GetFreshContainerListAsync();
        Task<List<TagDTO>> GetAllTagsAsync();
        Task<StorageContainer> SaveOrUpdateContainerAsync(StorageContainer container, IEnumerable<TagDTO> tags);
        Task<bool> DoesContainerHaveContentAsync(int id);
        Task<List<StorageContentDTO>> GetContentVisibleInContainerAsync(StorageContainer container);
        Task<List<PathNode>> GetReadableDefaultPathAsync(StorageContainer container);
        Task<List<PathNode>> GetReadableCurrentPathAsync(StorageContainer container);
    }
}
