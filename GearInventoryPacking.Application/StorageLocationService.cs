using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class StorageLocationService : IStorageLocationService
    {   
        private readonly ILogger<StorageLocationService> logger;
        private readonly IInventoryRepository inventoryRepository;

        public StorageLocationService(ILogger<StorageLocationService> logger, IInventoryRepository inventoryRepository)
        {
            this.logger = logger;
            this.inventoryRepository = inventoryRepository;
        }
        public async Task<List<StorageLocation>> GetLocationListAsync()
        {
            logger.LogInformation("Retrieving all storage locations.");

            return await inventoryRepository.GetAllStorageLocationsAsync();
        }
        public async Task<bool> IsLocationNameDuplicateAsync(string locationName, int id)
        {
            return await inventoryRepository.IsLocationNameDuplicate(locationName, id);
        }
        public async Task SaveOrUpdateLocationAsync(StorageLocation location)
        {
            if( string.IsNullOrWhiteSpace(location.Name) ) throw new ArgumentNullException("Location name cannot be empty.");

            else if (await inventoryRepository.IsLocationNameDuplicate(location.Name, location.Id))
            {
                throw new DuplicateLocationNameException($"A location named {location.Name} already exsist.");
            }

            await inventoryRepository.SaveLocationAsync(location);
            logger.LogInformation($"Location {location.Name} ID: {location.Id} saved/updated.");
        }

        public StorageLocation CreateLocation(string name, string description = "")
        {
            return new StorageLocation(name, description);
        }

        public async Task<StorageLocation> GetStorageLocationByIdAsync(int id)
        {
            return await inventoryRepository.GetStorageLocationById(id);
        }

        public StorageLocation GetStorageLocationByName(string name)
        {
            throw new NotImplementedException();
        }

        public async Task DeleteLocationAsync(int locationId)
        {
            try
            {
                var locationName = await inventoryRepository.DeleteLocationAsync(locationId);
                logger.LogWarning($"Location {locationName} with ID: {locationId} successfully deleted.");
            }
            catch (StorageLocationNotFoundException e)
            {
                logger.LogWarning(e, $"Attempted to delete non-exsisten location ID:{locationId}.");
                throw;
            }
            catch (CannotDeleteLocationException e)
            {
                logger.LogError(e, $"Failed to delete Location ID: {locationId}");
                throw;
            }
        }

        public async Task GetItemsAndContainersCurrentlyInLocationAsync(int locationId)
        {
            //TODO Implement
            return;
        }

        public async Task GetItemsAndContainersMissingFromLocationAsync(int locationId)
        {
            return;
        }
    }
}
