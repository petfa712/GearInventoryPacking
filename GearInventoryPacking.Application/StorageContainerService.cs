using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class StorageContainerService : IStorageContainerService
    {
        private readonly ILogger<StorageContainerService> logger;
        private readonly IInventoryRepository repository;
        public StorageContainerService(ILogger<StorageContainerService> logger, IInventoryRepository inventoryRepository)
        {
            this.logger = logger;
            repository = inventoryRepository;
        }
        public StorageContainer CreateContainer(string name, string description = "")
        {
            throw new NotImplementedException();
            int todo;
        }

        public Task DeleteContainerAsync(int containerId)
        {
            throw new NotImplementedException();
            int todo;
        }

        public bool DoesContainerHaveContent(StorageContainer container)
        {
            throw new NotImplementedException();
            int todo;
        }

        public Task<List<StorageContainer>> GetContainerListAsync()
        {
            return repository.GetAllContainersAsync();
        }

        public IEnumerable<StorageContentDTO> GetContentVisibleInContainer(StorageContainer container)
        {
            throw new NotImplementedException();
            int todo;
        }

        public IEnumerable<StorageContentDTO> GetContentMissingFromContainer(StorageContainer container)
        {
            throw new NotImplementedException();
            int todo;
        }

        public Task<StorageContainer> GetStorageContainerByIdAsync(int id)
        {
            throw new NotImplementedException();
            int todo;
        }

        public StorageContainer GetStorageContainerByName(string name)
        {
            throw new NotImplementedException();
            int todo;
        }

        public Task SaveOrUpdateContainerAsync(StorageLocation location)
        {
            throw new NotImplementedException();
            int todo;
        }

        public async Task<bool> IsContainerNameDuplicateAsync(string name, int id)
        {
            throw new NotImplementedException();
#warning IsContainerNameDuplicate not implemented
        }
    }
}
