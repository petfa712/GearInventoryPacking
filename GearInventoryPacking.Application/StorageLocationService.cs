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
        IUnitOfWorkFactory unitOfWorkFactory,
        IContentHierarchyService contentHierarchyService) : IStorageLocationService
    {
        private readonly ILogger<StorageLocationService> logger = logger;
        private readonly IContentHierarchyService contentHierarchyService = contentHierarchyService;

        public async Task<List<StorageLocation>> GetLocationListAsync()
        {
            logger.LogInformation("Retrieving all storage locations.");

            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository.GetAllStorageLocationsAsync().ConfigureAwait(false);
        }

        public async Task<bool> IsLocationNameDuplicateAsync(string locationName, int id)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository.IsLocationNameDuplicate(locationName, id).ConfigureAwait(false);
        }

        public async Task<StorageLocation> SaveOrUpdateLocationAsync(StorageLocation location)
        {
            if (string.IsNullOrWhiteSpace(location.Name))
                throw new ArgumentException("Location name is required.", nameof(location));

            await using var unitOfWork = unitOfWorkFactory.Create();
            var updatedLocation = await unitOfWork.Repository.SaveLocationAsync(location).ConfigureAwait(false);

            try
            {
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
            }
            catch (DataPersistenceException ex)
            {
                if (ex.InnerException?.InnerException?.Message.Contains("UNIQUE constraint failed") == true)
                {
                    throw new DuplicateLocationNameException(location.Name, ex);
                }
                throw;
            }

            logger.LogInformation("Location {location.Name} ID: {location.Id} saved/updated.", location.Name, location.Id);

            return updatedLocation;
        }

        public StorageLocation CreateLocation(string name, string description = "")
        {
            return new StorageLocation(name, description);
        }

        public async Task<StorageLocation> GetStorageLocationByIdAsync(int id)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository.GetStorageLocationWithAllContentIncludedById(id).ConfigureAwait(false);
        }

        public async Task DeleteLocationAsync(int locationId)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();

            string locationName;
            try
            {
                locationName = await unitOfWork.Repository.DeleteLocationAsync(locationId).ConfigureAwait(false);
            }
            catch (StorageLocationNotFoundException e)
            {
                logger.LogWarning(e, "Attempted to delete non-exsisten location ID:{locationId}.", locationId);
                throw;
            }

            try
            {
                await unitOfWork.SaveChangesAsync().ConfigureAwait(false);
            }
            catch (DataPersistenceException e)
            {
                logger.LogError(e, "Failed to delete Location ID: {locationId}", locationId);
                throw new CannotDeleteLocationException(
                    $"Location {locationName} cannot be deleted because it is still referenced by one or more containers or items. Please move contents first.", e);
            }

            logger.LogWarning("Location {locationName} with ID: {locationId} successfully deleted.", locationName, locationId);
        }

        public async Task<bool> DoesLocationHaveContentAsync(int id)
        {
            await using var unitOfWork = unitOfWorkFactory.Create();
            return await unitOfWork.Repository.DoesLocationHaveContentAsync(id);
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
