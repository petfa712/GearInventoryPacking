using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Infrastructure.Repositories
{
    public class InventoryRepository(AppDbContext appDbContext, ILogger<InventoryRepository> logger, IPathProvider pathProvider) : IInventoryRepository
    {
        private readonly AppDbContext context = appDbContext;
        private readonly ILogger<InventoryRepository> logger = logger;
        private readonly IPathProvider pathProvider = pathProvider;

        public void ClearTracker()
        {
            context.ChangeTracker.Clear();
        }

        public async Task<IDbContextTransaction> BeginTransactionAsync()
        {
            return await context.Database.BeginTransactionAsync();
        }

        public async Task SaveChangesAsync()
        {
            await context.SaveChangesAsync();
        }

        // =================================================================
        // ITEMS
        // =================================================================
        public async Task<Item> AddItemAsync(Item item)
        {
            try
            {
                context.Items
                    .Add(item);

                await context
                    .SaveChangesAsync()
                    .ConfigureAwait(false);

                logger.LogInformation("Successfully added new item with ID {item.Id}", item.Id);
                return item;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Database error adding item: {item.Name}", item.Name);
                throw new Exception($"Database error adding item: {ex.Message}", ex);
            }
        }

        public async Task UpdateItemAsync(Item item)
        {
            try
            {
                context.Items
                    .Update(item);

                await context
                    .SaveChangesAsync()
                    .ConfigureAwait(false);

                logger.LogInformation("Successfully updated item {item.Id} ({item.Name})", item.Id, item.Name);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Database error updating item {item.Id} ({item.Name})", item.Id, item.Name);
                throw new Exception($"Database error updating item: {ex.Message}", ex);
            }
        }

        public void UpdateItemsBulkAsync(IEnumerable<Item> items)
        {
            context.Items
               .UpdateRange(items);
        }

        public async Task<string> DeleteItemAsync(int itemId)
        {
            var item = await context.Items
                .FindAsync(itemId)
                .ConfigureAwait(false) ?? throw new ItemNotFoundException($"Cannot delet item with ID:{itemId}. Item does not exist.");
            try
            {
                var name = item.Name;
                context.Items.Remove(item);

                await context.SaveChangesAsync().ConfigureAwait(false);
                return name;
            }
            catch (DbUpdateException ex)
            {
                logger.LogError(ex, "Database error deleting item with ID: {item.Id} and Name: {item.Name}. Likely due to foreign key constraint.", item.Name, itemId);

                throw new CannotDeleteItemException(
                $"Database error deleting item {item.Name}. Likely due to foreign key constraint.", ex);
            }
        }
        public async Task<List<Item>> GetAllItemsAsync()
        {
            return await context.Items
                .AsNoTracking()
                .Include(i => i.CurrentStorageLocation)
                .Include(i => i.ItemTags)
                    .ThenInclude(it => it.Tag)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<List<Item>> GetItemsByTagAsync(int tagId)
        {
            return await context.Items
                .AsNoTracking()
                .Where(item => item.ItemTags.Any(t => t.TagId == tagId))
                .Include(item => item.CurrentStorageLocation)
                .Include(item => item.DefaultStorageLocation)
                .Include(item => item.ItemTags)
                    .ThenInclude(ct => ct.Tag)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<Item?> GetItemByIdAsync(int itemId)
        {
            return await context.Items
                .AsNoTracking()
                .Include(i => i.ItemTags)
                    .ThenInclude(it => it.Tag)
                .FirstOrDefaultAsync(item => item.Id == itemId)
                .ConfigureAwait(false);
        }


        public async Task<Item?> GetItemWithTrackingByIdAsync(int id)
        {
            return await context.Items
                .Include(i => i.DefaultContainer)
                .Include(i => i.CurrentContainer)
                .FirstOrDefaultAsync(i => i.Id == id)
                .ConfigureAwait(false);
        }

        public async Task<List<Item>> GetItemsWithTrackingByIdsAsync(List<int> ids)
        {
            return await context.Items
                .Where(item => ids.Contains(item.Id))
                .Include(i => i.DefaultContainer)
                .Include(i => i.CurrentContainer)
                .ToListAsync();
        }

        public async Task<Item?> GetItemWithRelatedDataByIdAsync(int itemId)
        {
            return await context.Items
                .AsNoTracking()
                .Include(item => item.CurrentContainer)
                .Include(item => item.CurrentStorageLocation)
                .Include(item => item.DefaultContainer)
                .Include(item => item.DefaultStorageLocation)
                .Include(i => i.ItemTags)
                    .ThenInclude(it => it.Tag)
                .FirstOrDefaultAsync(item => item.Id == itemId)
                .ConfigureAwait(false);
        }

        public async Task<bool> IsItemNameDuplicate(string itemName, int id)
        {
#pragma warning disable CA1862 // Use the 'StringComparison' method overloads to perform case-insensitive string comparisons
            //Not applicable in db contexts. Will cause crashes. 
            return await context.Items
                .AnyAsync(item => item.Name.ToLower() == itemName.ToLower() && item.Id != id)
                .ConfigureAwait(false);
        }

        // =================================================================
        // CONTAINERS
        // =================================================================

        public async Task<StorageContainer> AddContainerAsync(StorageContainer container)
        {
            try
            {
                context.Containers
                    .Add(container);

                await context
                    .SaveChangesAsync()
                    .ConfigureAwait(false);

                logger.LogInformation("Successfully added new container with ID {container.Id}", container.Id);
                return container;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Database error adding container: {container.Name}", container.Name);
                throw new Exception($"Database error adding container: {ex.Message}", ex);
            }
        }

        public async Task UpdateContainerAsync(StorageContainer container)
        {
            try
            {
                context.Containers
                    .Update(container);

                await context
                    .SaveChangesAsync()
                    .ConfigureAwait(false);

                logger.LogInformation("Successfully updated container {container.Id} ({container.Name})", container.Id, container.Name);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Database error updating container {container.Id} ({container.Name})", container.Id, container.Name);
                throw new Exception($"Database error updating container: {ex.Message}", ex);
            }
        }

        public void UpdateContainersBulkAsync(IEnumerable<StorageContainer> containers)
        {
            context.Containers
                .UpdateRange(containers);
        }

        public async Task<string> DeleteContainerAsync(int containerId)
        {
            var container = await context.Containers
                .FindAsync(containerId)
                .ConfigureAwait(false) ?? throw new StorageContainerNotFoundException($"Cannot delet container with ID:{containerId}. Container does not exist.");
            try
            {
                var name = container.Name;
                context.Containers.Remove(container);

                await context.SaveChangesAsync().ConfigureAwait(false);
                return name;
            }
            catch (DbUpdateException ex)
            {
                logger.LogError(ex, "Database error deleting container with ID: {containerId} and Name: {container.Name}. Likely due to foreign key constraint.", containerId, container.Name);

                throw new CannotDeleteContainerException(
                $"Container {container.Name} cannot be deleted because it is still referenced by one or more containers or items. Please move contents first.", ex);
            }
        }

        public async Task<List<StorageContainer>> GetAllContainersAsync()
        {
            return await context.Containers
                .AsNoTracking()
                .Include(container => container.CurrentStorageLocation)
                .Include(container => container.DefaultStorageLocation)
                .Include(c => c.ContainerTags)
                    .ThenInclude(ct => ct.Tag)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<List<StorageContainer>> GetContainersByTagAsync(int tagId)
        {
            return await context.Containers
                .AsNoTracking()
                .Where(c => c.ContainerTags.Any(t => t.TagId == tagId))
                .Include(container => container.CurrentStorageLocation)
                .Include(container => container.DefaultStorageLocation)
                .Include(container => container.ContainerTags)
                    .ThenInclude(ct => ct.Tag)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<StorageContainer> GetStorageContainerWithAllContentIncludedById(int id)
        {
            var container = await context.Containers
                .AsNoTracking()
                .AsSplitQuery()
                .Where(container => container.Id == id)
                .Include(container => container.CurrentChildContainers)
                    .ThenInclude(childContainer => childContainer.ContainerTags)
                        .ThenInclude(ct => ct.Tag)
                .Include(container => container.CurrentItems)
                    .ThenInclude(childItem => childItem.ItemTags)
                        .ThenInclude(it => it.Tag)
                .Include(container => container.DefaultChildContainers)
                .Include(container => container.DefaultItems)
                .Include(c => c.ContainerTags)
                    .ThenInclude(ct => ct.Tag)
                .FirstOrDefaultAsync()
                .ConfigureAwait(false);

            if (container == null)
            {
                logger.LogError("Failed to find storageContainer with ID {id}.", id);
                throw new StorageLocationNotFoundException($"Storage container with ID {id} not found.");
            }
            return container;
        }

        public async Task<StorageContainer?> GetContainerByIdAsync(int id)
        {
            return await context.Containers
                .AsNoTracking()
                .Include(c => c.DefaultParentContainer)
                .Include(c => c.CurrentParentContainer)
                .Include(c => c.ContainerTags)
                    .ThenInclude(ct => ct.Tag)
                .FirstOrDefaultAsync(c => c.Id == id)
                .ConfigureAwait(false);
        }

        public async Task<List<StorageContainer>> GetContainersByIdsAsync(List<int> ids)
        {
            return await context.Containers
                .AsNoTracking()
                .Where(container => ids.Contains(container.Id))
                .Include(c => c.ContainerTags)
                    .ThenInclude(ct => ct.Tag)
                .ToListAsync();
        }

        public async Task<StorageContainer?> GetContainerWithTrackingByIdAsync(int id)
        {
            return await context.Containers
                .Include(c => c.DefaultParentContainer)
                .Include(c => c.CurrentParentContainer)
                .FirstOrDefaultAsync(c => c.Id == id)
                .ConfigureAwait(false);
        }

        public async Task<List<StorageContainer>> GetContainersWithTrackingByIdsAsync(IEnumerable<int> ids)
        {
            return await context.Containers
                .Where(container => ids.Contains(container.Id))
                .Include(c => c.DefaultParentContainer)
                .Include(c => c.CurrentParentContainer)
                .ToListAsync();
        }

        public async Task<Dictionary<int, string>> GetContainerNamesByIdsAsync(IEnumerable<int> ids)
        {
            return await context.Containers
                .Where(c => ids.Contains(c.Id))
                .Select(c => new { c.Id, c.Name })
                .ToDictionaryAsync(c => c.Id, c => c.Name);
        }

        public async Task<List<StorageContainer>> GetContainerDescendantsByPathAsync(string pathPrefix, bool isDefaultPath)
        {
            if (isDefaultPath)
            {
                return await context.Containers
                    .AsNoTracking()
                    .Where(c => c.DefaultPath.StartsWith(pathPrefix))
                    .Include(c => c.ContainerTags)
                        .ThenInclude(ct => ct.Tag)
                    .ToListAsync()
                    .ConfigureAwait(false);
            }

            return await context.Containers
                .AsNoTracking()
                .Where(c => c.CurrentPath.StartsWith(pathPrefix))
                .Include(c => c.ContainerTags)
                    .ThenInclude(ct => ct.Tag)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<List<StorageContainer>> GetContainerDescendantsWithTrackingByPathAsync(string pathPrefix, bool isDefaultPath)
        {
            if (isDefaultPath)
            {
                return await context.Containers
                    .Where(c => c.DefaultPath.StartsWith(pathPrefix))
                    .ToListAsync()
                    .ConfigureAwait(false);
            }

            return await context.Containers
                .Where(c => c.CurrentPath.StartsWith(pathPrefix))
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<List<Item>> GetItemDescendantsByPathAsync(string pathPrefix, bool isDefaultPath)
        {
            if (isDefaultPath)
            {
                return await context.Items
                    .AsNoTracking()
                    .Where(i => i.DefaultPath.StartsWith(pathPrefix))
                    .Include(i => i.ItemTags)
                        .ThenInclude(it => it.Tag)
                    .ToListAsync()
                    .ConfigureAwait(false);
            }

            return await context.Items
                .AsNoTracking()
                .Where(i => i.CurrentPath.StartsWith(pathPrefix))
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<List<Item>> GetItemDescendantsWithTrackingByPathAsync(string pathPrefix, bool isDefaultPath)
        {
            if (isDefaultPath)
            {
                return await context.Items
                    .Where(i => i.DefaultPath.StartsWith(pathPrefix))
                    .ToListAsync()
                    .ConfigureAwait(false);
            }

            return await context.Items
                .Where(i => i.CurrentPath.StartsWith(pathPrefix))
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task UpdateContainersRangeAsync(IEnumerable<StorageContainer> containers)
        {
            context.Containers.UpdateRange(containers);
            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        public async Task UpdateItemsRangeAsync(IEnumerable<Item> items)
        {
            context.Items.UpdateRange(items);
            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        public async Task<bool> IsContainerNameDuplicate(string containerName, int id)
        {
            return await context.Containers
                .AnyAsync(container => container.Name.ToLower() == containerName.ToLower() && container.Id != id)
                .ConfigureAwait(false);
        }

        public async Task<bool> DoesContainerHaveContent(int id)
        {
            var hasItems = await context.Items
                .AnyAsync(i => i.CurrentContainerId == id || i.DefaultContainerId == id);

            if (hasItems) return true;

            var hasContainers = await context.Containers
                .AnyAsync(c => c.CurrentParentContainerId == id || c.DefaultParentContainerId == id);

            return hasContainers;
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
                    .FirstOrDefaultAsync(location => location.Id == locationToSave.Id) ?? throw new KeyNotFoundException($"Location with ID {locationToSave.Id} not found.");

                existingLocation.SetLocationName(locationToSave.Name);
                existingLocation.SetLocationDescription(locationToSave.Description);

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
        public async Task<StorageLocation?> GetStorageLocationLightByIdAsync(int id)
        {
            return await context.StorageLocations
                .FindAsync(id)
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
                .Include(location => location.CurrentContainers)
                    .ThenInclude(c => c.ContainerTags)
                        .ThenInclude(ct => ct.Tag)
                .Include(location => location.CurrentItems)
                    .ThenInclude(item => item.CurrentContainer)
                .Include(location => location.CurrentItems)
                    .ThenInclude(i => i.ItemTags)
                        .ThenInclude(it => it.Tag)
                .Include(location => location.DefaultContainers)
                    .ThenInclude(container => container.DefaultParentContainer)
                .Include(location => location.DefaultContainers)
                    .ThenInclude(c => c.ContainerTags)
                        .ThenInclude(ct => ct.Tag)
                .Include(location => location.DefaultItems)
                    .ThenInclude(item => item.DefaultContainer)
                .Include(location => location.DefaultItems)
                    .ThenInclude(i => i.ItemTags)
                        .ThenInclude(it => it.Tag)
                .FirstOrDefaultAsync()
                .ConfigureAwait(false);

            if (location == null)
            {
                logger.LogError("Failed to find storagelocation with ID {id}.", id);
                throw new StorageLocationNotFoundException($"Storage location with ID {id} not found.");
            }
            return location;
        }

        public async Task<Dictionary<int, string>> GetLocationNamesByIdsAsync(IEnumerable<int> ids)
        {
            return await context.StorageLocations
                .AsNoTracking()
                .Where(l => ids.Contains(l.Id))
                .Select(l => new { l.Id, l.Name })
                .ToDictionaryAsync(l => l.Id, c => c.Name);
        }

        public async Task<string?> GetLocationNameByIdAsync(int? id)
        {
            if (id == null) return null;

            return await context.StorageLocations
                .AsNoTracking()
                .Where(l => l.Id == id)
                .Select(l => l.Name)
                .FirstOrDefaultAsync();
        }

        public async Task<bool> IsLocationNameDuplicate(string locationName, int id)
        {
            return await context.StorageLocations
                .AnyAsync(location => location.Name.ToLower() == locationName.ToLower() && location.Id != id)
                .ConfigureAwait(false);
        }

        public async Task<bool> DoesLocationHaveContentAsync(int id)
        {
            var hasItems = await context.Items
                .AnyAsync(i => i.CurrentStorageLocationId == id || i.DefaultStorageLocationId == id);

            if (hasItems) return true;

            var hasContainers = await context.Containers
                .AnyAsync(c => c.CurrentStorageLocationId == id || c.DefaultStorageLocationId == id);

            return hasContainers;
        }

        public async Task<string> DeleteLocationAsync(int locationId)
        {
            var location = await context.StorageLocations
                .FindAsync(locationId)
                .ConfigureAwait(false) ?? throw new StorageLocationNotFoundException($"Cannot delet location with ID:{locationId}. Location does not exist.");
            try
            {
                var name = location.Name;
                context.StorageLocations.Remove(location);

                await context.SaveChangesAsync().ConfigureAwait(false);
                return name;
            }
            catch (DbUpdateException ex)
            {
                logger.LogError(ex, "Database error deleting location with ID: {locationID} and NAme: {location.Name}. Likely due to foreign key constraint.", locationId, location.Name);

                throw new CannotDeleteLocationException(
                $"Location {location.Name} cannot be deleted because it is still referenced by one or more containers or items. Please move contents first.", ex);
            }
        }

        // TAGS

        public async Task AddTagsBulkAsync(int tagId, IEnumerable<int> itemIds, IEnumerable<int> containerIds)
        {
            if (containerIds != null && containerIds.Any())
            {

                var containerLinks = containerIds.Select(cId => new ContainerTag
                {
                    ContainerId = cId,
                    TagId = tagId
                });

                await context.Set<ContainerTag>().AddRangeAsync(containerLinks);
            }

            if (itemIds != null && itemIds.Any())
            {
                var itemLinks = itemIds.Select(iId => new ItemTag
                {
                    ItemId = iId,
                    TagId = tagId
                });

                await context.Set<ItemTag>().AddRangeAsync(itemLinks);
            }
            await context.SaveChangesAsync();
        }

        public async Task<List<Tag>> GetAllTagsAsync()
        {
            return await context.Tags
                .AsNoTracking()
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<Tag> GetTagByIdAsync(int id)
        {
            return await context.Tags
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id)
                .ConfigureAwait(false) ??
                throw new KeyNotFoundException($"Tag with id {id} not found.");
        }

        public async Task UpdateContainerTagsAsync(int containerId, IEnumerable<TagDTO> tags)
        {
            await ClearExistingContainerTagLinksAsync(containerId);

            foreach (var tagDto in tags)
            {
                await AddContainerTagLinkAsync(containerId, tagDto);
            }

            await context.SaveChangesAsync();
        }

        public async Task UpdateItemTagsAsync(int itemId, IEnumerable<TagDTO> tags)
        {
            await ClearExistingItemTagLinksAsync(itemId);

            foreach (var tagDto in tags)
            {
                await AddItemTagLinkAsync(itemId, tagDto);
            }

            await context.SaveChangesAsync();
        }

        public async Task<int> RemoveContainerTagAsync(int tagId, int containerId)
        {
            var affectedRows = await context.Set<ContainerTag>()
                .Where(containerTag => containerTag.TagId == tagId && containerTag.ContainerId == containerId)
                .ExecuteDeleteAsync();

            return affectedRows;
        }

        public async Task<int> RemoveItemTagAsync(int tagId, int itemId)
        {
            try
            {
                var affectedRows = await context.Set<ItemTag>()
                    .Where(itemTag => itemTag.TagId == tagId && itemTag.ItemId == itemId)
                    .ExecuteDeleteAsync();

                return affectedRows;
            }
            catch (Exception e)
            {
                logger.LogError("Error when removing itemTag with tagId: {tagId} and itemId: {itemId}. Inner exception: {e}", tagId, itemId, e);
                throw;
            }
        }

        // --- Helper Methods ---

        private async Task ClearExistingContainerTagLinksAsync(int containerId)
        {
            var existingLinks = await context.Set<ContainerTag>()
                .Where(ct => ct.ContainerId == containerId)
                .ToListAsync();

            if (existingLinks.Count != 0)
            {
                context.Set<ContainerTag>().RemoveRange(existingLinks);
            }
        }

        private async Task ClearExistingItemTagLinksAsync(int itemId)
        {
            var existingLinks = await context.Set<ItemTag>()
                .Where(it => it.ItemId == itemId)
                .ToListAsync();

            if (existingLinks.Count != 0)
            {
                context.Set<ItemTag>().RemoveRange(existingLinks);
            }
        }

        private async Task AddContainerTagLinkAsync(int containerId, TagDTO tagDto)
        {
            Tag? tagEntity;

            tagEntity = await GetOrCreateTagAsync(tagDto);

            var newLink = new ContainerTag
            {
                ContainerId = containerId,
                Tag = tagEntity
            };

            await context.Set<ContainerTag>().AddAsync(newLink);
        }

        private async Task AddItemTagLinkAsync(int itemId, TagDTO tagDto)
        {
            var tagEntity = await GetOrCreateTagAsync(tagDto);

            var newLink = new ItemTag
            {
                ItemId = itemId,
                Tag = tagEntity
            };

            await context.Set<ItemTag>().AddAsync(newLink);
        }

        private async Task<Tag> GetOrCreateTagAsync(TagDTO tagDto)
        {
            if (tagDto.Id > 0)
            {
                var tagEntity = context.Tags.Local.FirstOrDefault(t => t.Id == tagDto.Id);
                if (tagEntity == null)
                {
                    tagEntity = new Tag { Id = tagDto.Id };
                    context.Tags.Attach(tagEntity);
                }
                return tagEntity;
            }

            var newTag = new Tag { Name = tagDto.Name, ColorHex = tagDto.ColorHex };
            await context.Tags.AddAsync(newTag);
            return newTag;
        }


        // ##### Other ######
        public async Task<string> CreateTemporaryBackupAsync()
        {
            string tempPath = pathProvider.GetTemporaryCachePath("export_temp.db");

            if (File.Exists(tempPath)) File.Delete(tempPath);

            using (var sourceConnection = new SqliteConnection(context.Database.GetConnectionString()))
            using (var destinationConnection = new SqliteConnection($"Data Source={tempPath}"))
            {
                await sourceConnection.OpenAsync();
                await destinationConnection.OpenAsync();

                sourceConnection.BackupDatabase(destinationConnection);
            }


            SqliteConnection.ClearPool(new SqliteConnection($"Data Source={tempPath}"));

            return tempPath;
        }

        public async Task<bool> ValidateDatabaseSchemaAsync(string filePath)
        {
            try
            {
                using var connection = new SqliteConnection($"Data Source={filePath}");
                await connection.OpenAsync();

                var integrityCmd = connection.CreateCommand();
                integrityCmd.CommandText = "PRAGMA integrity_check;";
                if ((await integrityCmd.ExecuteScalarAsync())?.ToString()?.ToLower() != "ok") return false;

                var versionCmd = connection.CreateCommand();
                versionCmd.CommandText = "PRAGMA user_version;";
                var version = Convert.ToInt32(await versionCmd.ExecuteScalarAsync());

                return version == 48;
            }
            catch { return false; }
        }

        public async Task ReplaceDatabaseFileAsync(string sourcePath)
        {
            string targetPath = context.Database.GetDbConnection().DataSource;

            await context.Database.CloseConnectionAsync();
            SqliteConnection.ClearAllPools();

            File.Copy(sourcePath, targetPath, overwrite: true);
        }

    }
}