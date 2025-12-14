using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Repos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Infrastructure.Repositories
{
    public class InventoryRepository : IInventoryRepository
    {
        private readonly AppDbContext context;
        private readonly ILogger<InventoryRepository> logger;

        public InventoryRepository(AppDbContext _appDbContext, ILogger<InventoryRepository> _logger)
        {
            context = _appDbContext;
            logger = _logger;
        }

        // =================================================================
        // ITEMS
        // =================================================================
        public async Task SaveItemAsync(Item item)
        {
            if (item.Id == 0)
            {
                context.Items.Add(item);
            }
            else
            {
                context.Items.Update(item);
            }

            await context
                .SaveChangesAsync()
                .ConfigureAwait(false);
        }

        public async Task<Item?> GetItemByIdAsync(int itemId)
        {
            return await context.Items
                .FindAsync(itemId)
                .ConfigureAwait(false);
        }

        public async Task<Item?> GetItemWithRelatedDataByIdAsync(int itemId)
        {
            return await context.Items
                .Include(item => item.CurrentContainer)
                .Include(item => item.CurrentStorageLocation)
                .Include(item => item.DefaultContainer)
                .Include(item => item.DefaultStorageLocation)
                .Include(item => item.ItemTags)
                .FirstOrDefaultAsync()
                .ConfigureAwait(false);
        }

        public async Task<List<Item>> GetItemsInContainerAsync(int containerId)
        {
            return await context.Items
                .Where(item => item.CurrentContainerId == containerId)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<List<Item>> GetDefaultItemsForContainerAsync(int containerId)
        {
            return await context.Items
                .Where(item => item.DefaultContainerId == containerId)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<List<Item>> GetItemsInStorageLocationAsync(int locationId)
        {
            var containerIdList = await context.Containers
                .Where(container => container.CurrentStorageLocationId != locationId)
                .Select(container => (int?)container.Id)
                .ToListAsync()
                .ConfigureAwait(false);

            return await context.Items
                .Where(item => item.CurrentStorageLocationId == locationId ||
                               containerIdList.Contains(item.CurrentContainerId))
                .AsNoTracking()
                .ToListAsync()
                .ConfigureAwait(false);
        }

        // =================================================================
        // CONTAINERS
        // =================================================================
        public async Task SaveContainerAsync(StorageContainer container)
        {
            if (container.Id == 0)
            {
                context.Containers.Add(container);
            }
            else
            {
                context.Containers.Update(container);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        public async Task<List<StorageContainer>> GetAllContainersAsync()
        {
            return await context.Containers
                .Include(container => container.CurrentStorageLocation)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<List<StorageContainer>> GetContainersInLocationAsync(int locationId)
        {
            return await context.Containers
                .Where(container => container.CurrentStorageLocationId == locationId)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        // =================================================================
        // LOCATIONS
        // =================================================================
        public async Task<StorageLocation> SaveLocationAsync(StorageLocation locationToSave)
        {
            var newLocationId = 0;

            if (locationToSave.Id == newLocationId)
            {
                context.StorageLocations.Add(locationToSave);
                await context
                    .SaveChangesAsync()
                    .ConfigureAwait(false);
                return locationToSave;
            }

            try
            {
                var existingLocation = await context.StorageLocations
                    .FirstOrDefaultAsync(location => location.Id == location.Id);

                if (existingLocation == null)
                    throw new KeyNotFoundException($"Location with ID {locationToSave.Id} not found.");

                existingLocation.SetLocationName( locationToSave.Name);
                existingLocation.SetLocationDescription( locationToSave.Description );

                await context.SaveChangesAsync().ConfigureAwait(false);

                return existingLocation;
            }
            catch (DbUpdateException ex)
            {
                if (ex.InnerException?.Message.Contains("UNIQUE constraint failed") == true)
                {
                    throw new DuplicateLocationNameException(locationToSave.Name, ex);
                }
                throw;
            }
            catch (Exception ex)
            {
                throw new Exception($"Database error saving location: {ex.Message}", ex);
            }
        }

        public async Task BulkUpdateDefaultLocationForItemInContainerAsync(int containerId, int newStorageLocationId)
        {
            await context.Items
                .Where(item => item.DefaultContainerId == containerId)
                .ExecuteUpdateAsync(s => s.SetProperty(item => item.DefaultStorageLocationId, newStorageLocationId))
                .ConfigureAwait(false);
        }

        public async Task<List<StorageLocation>> GetAllStorageLocationsAsync()
        {
            return await context.StorageLocations
                .AsNoTracking()
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<StorageLocation> GetStorageLocationWithAllContentIncludedById(int id)
        {
            var location = await context.StorageLocations
                .AsNoTracking()
                .AsSplitQuery()
                .Where(location => location.Id == id)
                .Include(location => location.CurrentContainers)
                    .ThenInclude(container => container.CurrentParentContainer)
                .Include(location => location.CurrentItems)
                    .ThenInclude(item => item.CurrentContainer)
                .Include(location => location.DefaultContainers)
                    .ThenInclude(container => container.DefaultParentContainer)
                .Include(location => location.DefaultItems)
                    .ThenInclude(item => item.DefaultContainer)
                .FirstOrDefaultAsync()
                .ConfigureAwait(false);

            if (location == null)
            {
                logger.LogError($"Failed to find storagelocation with ID {id}.");
                throw new StorageLocationNotFoundException($"Storage location with ID {id} not found.");
            }
            return location;
        }

        public async Task<bool> IsLocationNameDuplicate(string locationName, int id)
        {
            return await context.StorageLocations
                .AnyAsync(location => location.Name.ToLower() == locationName.ToLower() && location.Id != id)
                .ConfigureAwait(false);
        }

        public async Task<string> DeleteLocationAsync(int locationId)
        {
            var location = await context.StorageLocations
                .FindAsync(locationId)
                .ConfigureAwait(false);

            if (location == null)
            {
                throw new StorageLocationNotFoundException($"Cannot delet location with ID:{locationId}. Location does not exist.");
            }
            try
            {
                var name = location.Name;
                context.StorageLocations.Remove(location);

                await context.SaveChangesAsync().ConfigureAwait(false);
                return name;
            }
            catch (DbUpdateException ex)
            {
                logger.LogError(ex, $"Database error deleting location {location.Name}. Likely due to foreign key constraint.", locationId);

                throw new CannotDeleteLocationException(
                $"Location {location.Name} cannot be deleted because it is still referenced by one or more containers or items. Please move contents first.", ex);
            }
        }

        public async Task<StorageLocation?> GetLocationWithContentsAsync(int locationId)
        {
            return await context.StorageLocations
                .AsNoTracking()
                .AsSplitQuery()
                .Where(location => location.Id == locationId)
                .Include(location => location.CurrentContainers
                    .Where(container => container.CurrentParentContainerId == null ||
                                    (container.CurrentParentContainer != null && container.CurrentParentContainer.CurrentStorageLocationId != locationId)))
                        .ThenInclude(containers => containers.CurrentItems)
                .Include(location => location.CurrentContainers
                    .Where(container => container.CurrentParentContainerId == null ||
                                (container.CurrentParentContainer != null && container.CurrentParentContainer.CurrentStorageLocationId != locationId)))
                        .ThenInclude(container => container.CurrentChildContainers)
                .Include(location => location.CurrentItems
                    .Where(item => item.CurrentContainerId == null ||
                                   (item.CurrentContainer != null && item.CurrentContainer.CurrentStorageLocationId != locationId)))
                .FirstOrDefaultAsync()
                .ConfigureAwait(false);
        }

        public async Task<StorageLocation?> GetLocationWithMissingContentAsync(int locationId)
        {
            return await context.StorageLocations
                .AsNoTracking()
                .AsSplitQuery()
                .Where(location => location.Id == locationId)
                .Include(location => location.DefaultContainers
                    .Where(container => container.CurrentStorageLocationId != locationId)
                    .Where(container => container.DefaultParentContainerId == null ||
                                            (container.DefaultParentContainer != null && container.DefaultParentContainer.CurrentStorageLocationId == locationId)))
                        .ThenInclude(containers => containers.CurrentItems)
                .Include(location => location.DefaultContainers
                    .Where(container => container.CurrentStorageLocationId != locationId)
                    .Where(container => container.DefaultParentContainerId == null ||
                                            (container.DefaultParentContainer != null && container.DefaultParentContainer.CurrentStorageLocationId == locationId)))
                        .ThenInclude(containers => containers.CurrentChildContainers)
                .Include(location => location.DefaultItems
                    .Where(item => item.CurrentStorageLocationId != locationId)
                    .Where(item => item.DefaultContainerId == null ||
                                   (item.DefaultContainer != null && item.DefaultContainer.CurrentStorageLocationId == locationId)))
                .FirstOrDefaultAsync()
                .ConfigureAwait(false);
        }

        public async Task<bool> HasAnyContentAsync(int locationId)
        {
            return await context.StorageLocations
                .AnyAsync(location => location.Id == locationId && (
                    location.CurrentContainers.Any() ||
                    location.DefaultContainers.Any() ||
                    location.CurrentItems.Any() ||
                    location.DefaultItems.Any()
                ))
                .ConfigureAwait(false);
        }
    }
}