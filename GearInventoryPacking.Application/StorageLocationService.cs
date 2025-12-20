using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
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
        private readonly IContentHierarchyService contentHierarchyService;

        public StorageLocationService(
            ILogger<StorageLocationService> logger,
            IInventoryRepository inventoryRepository,
            IContentHierarchyService contentHierarchyService)
        {
            this.logger = logger;
            this.inventoryRepository = inventoryRepository;
            this.contentHierarchyService = contentHierarchyService;
        }

        public async Task<List<StorageLocation>> GetLocationListAsync()
        {
            logger.LogInformation("Retrieving all storage locations.");
            return await inventoryRepository
                .GetAllStorageLocationsAsync()
                .ConfigureAwait(false);
        }

        public async Task<List<StorageLocation>> GetFreshLocationListAsync()
        {
            inventoryRepository.ClearTracker();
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
            return location.CurrentContainers.Count != 0 ||
                   location.DefaultContainers.Count != 0 ||
                   location.CurrentItems.Count != 0 ||
                   location.DefaultItems.Count != 0;
        }

        public IEnumerable<StorageContentDTO> GetContentVisibleInLocation(StorageLocation location)
        {
            if (location == null) throw new ArgumentNullException("Cannot get visible content, location is null.");

            List<StorageContentDTO> visibleContent = [];

            var visibleContainers = location.CurrentContainers?
                .Where(c => c.CurrentParentContainerId == null)
                ?? Enumerable.Empty<StorageContainer>();

            var childContainers = visibleContainers.Select(StorageContentFactory.Create).ToList();
            visibleContent.AddRange(childContainers);

            var visibleItems = location.CurrentItems?
                .Where(i => i.CurrentContainerId == null)
                ?? Enumerable.Empty<Item>();

            var childItems = visibleItems.Select(StorageContentFactory.Create).ToList();
            visibleContent.AddRange(childItems);

            return visibleContent;
        }

        public Task<IEnumerable<StorageContentDTO>> GetContentMissingFromLocation(StorageLocation location)
        {
            if (location == null) throw new ArgumentNullException("Cannot get missing content, location is null.");

            var expectedContainers = location.DefaultContainers ?? new List<StorageContainer>();
            var expectedItems = location.DefaultItems ?? new List<Item>();

            var missingContent = contentHierarchyService.DetermineMissingContent(
                expectedContainers,
                expectedItems,
                node => !node.CurrentLocationId.HasValue || node.CurrentLocationId.Value != location.Id
            );

            return Task.FromResult(missingContent );
        }
    }
}