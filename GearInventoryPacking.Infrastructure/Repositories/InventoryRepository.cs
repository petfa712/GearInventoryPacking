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

        //Items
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

            await context.SaveChangesAsync();
        }
        public async Task<Item?> GetItemByIdAsync(int itemId)
        {
            return await context.Items
                .FindAsync(itemId);
        }
        public async Task<Item?> GetItemWithRelatedDataByIdAsync(int itemId)
        {
            return await context.Items
                .Include(item => item.CurrentContainer)
                .Include(item => item.CurrentStorageLocation)
                .Include(item => item.DefaultContainer)
                .Include(item => item.DefaultStorageLocation)
                .Include(item => item.ItemTags)
                .FirstOrDefaultAsync();
        }
        public async Task<List<Item>> GetItemsInContainerAsync(int containerId)
        {
            return await context.Items
                .Where(item => item.CurrentContainerId == containerId)
                .ToListAsync();
        }
        public async Task<List<Item>> GetDefaultItemsForContainerAsync(int containerId)
        {
            return await context.Items
                .Where(item => item.DefaultContainerId == containerId)
                .ToListAsync();
        }
        public async Task<List<Item>> GetItemsInStorageLocationAsync(int locationId)
        {
            var containerIdList = await context.Containers
                .Where(container => container.CurrentStorageLocationId != locationId)
                .Select(container => (int?)container.Id)
                .ToListAsync();

            return await context.Items
                .Where(item => item.CurrentStorageLocationId == locationId ||
                containerIdList.Contains(item.CurrentContainerId))
                .AsNoTracking()
                .ToListAsync();
        }

        //Containers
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

            await context.SaveChangesAsync();
        }
        public async Task<List<StorageContainer>> GetAllContainersAsync()
        {
            return await context.Containers
                .Include(container => container.CurrentStorageLocation)
                .ToListAsync();
        }
        public async Task<List<StorageContainer>> GetContainersInLocationAsync(int locationId)
        {
            return await context.Containers
                .Where(container => container.CurrentStorageLocationId == locationId)
                .ToListAsync();
        }

        //Locations
        public async Task SaveLocationAsync(StorageLocation location)
        {
            if (location.Id == 0)
            {
                context.StorageLocations.Add(location);
            }

            else
            {
                context.StorageLocations.Update(location);
            }

            await context.SaveChangesAsync();
        }
        public async Task BulkUpdateDefaultLocationForItemInContainerAsync(int containerId, int newStorageLocationId)
        {
            await context.Items
                .Where(item => item.DefaultContainerId == containerId)
                .ExecuteUpdateAsync(s => s.SetProperty(item => item.DefaultStorageLocationId, newStorageLocationId));
        }
        public async Task<List<StorageLocation>> GetAllStorageLocationsAsync()
        {
            return await context.StorageLocations.AsNoTracking().ToListAsync();
        }
        public async Task<StorageLocation?> GetLocationByIdAsync(int locationId)
        {
            return await context.StorageLocations
                .Where(location => location.Id == locationId)
                .SingleOrDefaultAsync();
        }

        public async Task<StorageLocation> GetStorageLocationById(int id)
        {
            var location = await context.StorageLocations
                .Include(location => location.CurrentContainers)
                .Include(location => location.CurrentItems)
                .Include(location => location.DefaultContainers)
                .Include(location => location.DefaultItems)
                .FirstOrDefaultAsync(location => location.Id == id);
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
                .AnyAsync(location => location.Name.ToLower() == locationName.ToLower() && location.Id != id);
        }
        public async Task<StorageLocation?> GetLocationByNameAsync(string locationName)
        {
            return await context.StorageLocations
                .Where(location => location.Name.ToLower() == locationName.ToLower())
                .SingleOrDefaultAsync();
        }
        public async Task<string> DeleteLocationAsync(int locationId)
        {
            //#TODO: remember to 0/null check IDs in the class above this one. 
            var location = await context.StorageLocations
                .FindAsync(locationId);

            if (location == null)
            {
                throw new StorageLocationNotFoundException($"Cannot delet location with ID:{locationId}. Location does not exist.");
            }
            try
            {
                var name = location.Name;
                context.StorageLocations.Remove(location);

                await context.SaveChangesAsync();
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
                .FirstOrDefaultAsync();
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
                .FirstOrDefaultAsync();
        }
    }
}
