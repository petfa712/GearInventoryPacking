using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class StorageLocationService(
        ILogger<StorageLocationService> logger,
        IInventoryRepository inventoryRepository,
        IContentHierarchyService contentHierarchyService) : IStorageLocationService
    {
        private readonly ILogger<StorageLocationService> logger = logger;
        private readonly IInventoryRepository inventoryRepository = inventoryRepository;
        private readonly IContentHierarchyService contentHierarchyService = contentHierarchyService;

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
                throw new ArgumentNullException(location.Name);

            var updatedLocation = await inventoryRepository
                .SaveLocationAsync(location)
                .ConfigureAwait(false);

            logger.LogInformation("Location {location.Name} ID: {location.Id} saved/updated.", location.Name, location.Id);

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

                logger.LogWarning("Location {locationName} with ID: {locationId} successfully deleted.", locationName, locationId);
            }
            catch (StorageLocationNotFoundException e)
            {
                logger.LogWarning(e, "Attempted to delete non-exsisten location ID:{locationId}.", locationId);
                throw;
            }
            catch (CannotDeleteLocationException e)
            {
                logger.LogError(e, "Failed to delete Location ID: {locationId}", locationId);
                throw;
            }
        }

        public async Task<bool> DoesLocationHaveContentAsync(int id)
        {
            return await inventoryRepository.DoesLocationHaveContentAsync(id);
        }

        public async Task<IEnumerable<StorageContentDTO>> GetContentVisibleInLocationAsync(StorageLocation location)
        {
            ArgumentNullException.ThrowIfNull(location, nameof(StorageLocation));

            List<StorageContentDTO> visibleContent = MapToInitialDtos(location);

            await contentHierarchyService.AddPathsToMisplacedContentAsync(visibleContent);

            return visibleContent;
        }

        public async Task<IEnumerable<StorageContentDTO>> GetContentMissingFromLocationAsync(StorageLocation location)
        {
            ArgumentNullException.ThrowIfNull(location);

            var expectedContainers = location.DefaultContainers ?? [];
            var expectedItems = location.DefaultItems ?? [];

            return await contentHierarchyService.DetermineMissingContentAsync(
                expectedContainers,
                expectedItems,
                isPhysicallyMissingPredicate: node => 
                !node.CurrentLocationId.HasValue ||
                node.CurrentLocationId.Value != location.Id
            );
        }

        private static List<StorageContentDTO> MapToInitialDtos(StorageLocation location)
        {
            var childContainers = location.CurrentContainers?
                .Where(c => c.CurrentParentContainerId == null)
                .Select(c => StorageContentFactory.Create(c))
                .ToList();

            var childItems = location.CurrentItems?
                .Where(i => i.CurrentContainerId == null)
                .Select(i => StorageContentFactory.Create(i))
                .ToList();

            return [.. childContainers, .. childItems];
        }
    }
}