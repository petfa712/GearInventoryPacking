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

        public bool DoesLocationHaveContent(StorageLocation location)
        {
            return location.CurrentContainers.Any() ||
                   location.DefaultContainers.Any() ||
                   location.CurrentItems.Any() ||
                   location.DefaultItems.Any();
        }

        public IEnumerable<StorageContentDTO> GetContentVisibleInLocation(StorageLocation location)
        {
            if (location == null) throw new ArgumentNullException("Cannot get visible content, location is null.");

            var visibleContainers = location.GetVisibleContainers();
            var visibleItems = location.GetVisibleItems();

            List<StorageContentDTO> visibleContent = [];
            if (location.Id == 0) return visibleContent;

            visibleContent = StorageContentFactory
                .CreateCombinedList(visibleContainers, visibleItems)
                .ToList();

            return visibleContent;
        }

        public IEnumerable<StorageContentDTO> GetContentMissingFromLocationAsync(StorageLocation location)
        {
            if (location == null) throw new ArgumentNullException("Cannot get missing content, location is null.");

            var missingContainers = location.GetMissingContainers();
            var missingItems = location.GetMissingItems();

            List<StorageContentDTO> missingContent = [];
            if (location.Id == 0) return missingContent;

            missingContent = StorageContentFactory
                .CreateCombinedList(missingContainers, missingItems)
                .ToList();

            return missingContent;
        }
    }
}