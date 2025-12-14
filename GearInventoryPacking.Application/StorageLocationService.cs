using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class StorageLocationService : IStorageLocationsService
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
            return await inventoryRepository
                .GetAllStorageLocationsAsync()
                .ConfigureAwait(false);
        }

        public async Task<bool> IsLocationNameDuplicateAsync(string locationName, int id)
        {
            return await inventoryRepository
                .IsLocationNameDuplicate(locationName, id)
                .ConfigureAwait(false);
        }

        public async Task<StorageLocation> SaveOrUpdateLocationAsync(StorageLocation location)
        {
            if (string.IsNullOrWhiteSpace(location.Name))
                throw new ArgumentNullException("Location name cannot be empty.");

            else if (await IsLocationNameDuplicateAsync(location.Name, location.Id))
            {
                throw new DuplicateLocationNameException($"A location named {location.Name} already exsist.");
            }

            var updatedLocation = await inventoryRepository
                .SaveLocationAsync(location)
                .ConfigureAwait(false);

            logger.LogInformation($"Location {location.Name} ID: {location.Id} saved/updated.");

            return updatedLocation;
        }

        public StorageLocation CreateLocation(string name, string description = "")
        {
            return new StorageLocation(name, description);
        }

        public async Task<StorageLocation> GetStorageLocationByIdAsync(int id)
        {
            return await inventoryRepository
                .GetStorageLocationWithAllContentIncludedById(id)
                .ConfigureAwait(false);
        }

        public StorageLocation GetStorageLocationByName(string name)
        {
            throw new NotImplementedException();
        }

        public async Task DeleteLocationAsync(int locationId)
        {
            try
            {
                var locationName = await inventoryRepository
                    .DeleteLocationAsync(locationId)
                    .ConfigureAwait(false);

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

        public async Task<bool> DoesLocationHaveContentAsync(int locationId)
        {
            return await inventoryRepository
                .HasAnyContentAsync(locationId)
                .ConfigureAwait(false);
        }

        public async Task<IEnumerable<StorageContentDTO>> GetItemsAndContainersCurrentlyInLocationAsync(int locationId)
        {
            List<StorageContentDTO> currentContent = [];
            if (locationId == 0) return currentContent;

            var locationWithCurrentContent = await inventoryRepository
                .GetLocationWithContentsAsync(locationId)
                .ConfigureAwait(false);

            if (locationWithCurrentContent == null) return currentContent;

            currentContent = StorageContentFactory
                .CreateCombinedList(locationWithCurrentContent.CurrentContainers, locationWithCurrentContent.CurrentItems)
                .ToList();

            return currentContent;
        }

        public async Task<IEnumerable<StorageContentDTO>> GetItemsAndContainersMissingFromLocationAsync(int locationId)
        {
            List<StorageContentDTO> missingContent = [];
            if (locationId == 0) return missingContent;

            var locationWithMissingContent = await inventoryRepository
                .GetLocationWithMissingContentAsync(locationId)
                .ConfigureAwait(false);

            if (locationWithMissingContent == null) return missingContent;

            missingContent = StorageContentFactory
                .CreateCombinedList(locationWithMissingContent.DefaultContainers, locationWithMissingContent.DefaultItems)
                .ToList();
            return missingContent;
        }
    }
}