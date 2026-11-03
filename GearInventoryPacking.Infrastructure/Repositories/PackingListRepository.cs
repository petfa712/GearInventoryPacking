using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Repos;
using Microsoft.EntityFrameworkCore;

namespace GearInventoryPacking.Infrastructure.Repositories
{
    public class PackingListRepository(AppDbContext appDbContext) : IPackingListRepository
    {
        private readonly AppDbContext context = appDbContext;

        // =================================================================
        // PACKING LISTS
        // =================================================================
        public async Task<List<PackingList>> GetAllPackingListsAsync()
        {
            return await context.PackingLists
                .AsNoTracking()
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<PackingList?> GetPackingListByIdAsync(int packingListId)
        {
            return await context.PackingLists
                .AsNoTracking()
                .AsSplitQuery()
                .Include(list => list.Entries)
                    .ThenInclude(entry => entry.InventoryItem)
                .Include(list => list.Containers)
                    .ThenInclude(container => container.StorageContainer)
                .FirstOrDefaultAsync(list => list.Id == packingListId)
                .ConfigureAwait(false);
        }

        public async Task<PackingList?> GetPackingListWithTrackingByIdAsync(int packingListId)
        {
            return await context.PackingLists
                .FirstOrDefaultAsync(list => list.Id == packingListId)
                .ConfigureAwait(false);
        }

        public Task<PackingList> AddPackingListAsync(PackingList packingList)
        {
            context.PackingLists.Add(packingList);
            return Task.FromResult(packingList);
        }

        public Task UpdatePackingListAsync(PackingList packingList)
        {
            context.PackingLists.Update(packingList);
            return Task.CompletedTask;
        }

        public async Task<string> DeletePackingListAsync(int packingListId)
        {
            var packingList = await context.PackingLists
                .FindAsync(packingListId)
                .ConfigureAwait(false) ?? throw new PackingListNotFoundException($"Cannot delete packing list with ID:{packingListId}. Packing list does not exist.");

            // PackingContainer.ParentPackingContainerId is Restrict, so SQLite's own
            // ON DELETE CASCADE from PackingLists can't safely sweep a nested container
            // hierarchy on its own. Loading the containers so EF tracks them lets
            // SaveChanges order their DELETEs child-before-parent itself.
            var containers = await context.PackingContainers
                .Where(container => container.PackingListId == packingListId)
                .ToListAsync()
                .ConfigureAwait(false);
            context.PackingContainers.RemoveRange(containers);

            var name = packingList.Name;
            context.PackingLists.Remove(packingList);
            return name;
        }

        // =================================================================
        // ENTRIES
        // =================================================================
        public async Task<List<PackingListEntry>> GetEntriesByPackingListIdAsync(int packingListId)
        {
            return await context.PackingListEntries
                .AsNoTracking()
                .Where(entry => entry.PackingListId == packingListId)
                .Include(entry => entry.InventoryItem)
                .Include(entry => entry.PackingContainer)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<List<PackingListEntry>> GetEntriesWithTrackingByPackingListIdAsync(int packingListId)
        {
            return await context.PackingListEntries
                .Where(entry => entry.PackingListId == packingListId)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<PackingListEntry?> GetEntryWithTrackingByIdAsync(int entryId)
        {
            return await context.PackingListEntries
                .FirstOrDefaultAsync(entry => entry.Id == entryId)
                .ConfigureAwait(false);
        }

        public Task<PackingListEntry> AddEntryAsync(PackingListEntry entry)
        {
            context.PackingListEntries.Add(entry);
            return Task.FromResult(entry);
        }

        public Task AddEntriesRangeAsync(IEnumerable<PackingListEntry> entries)
        {
            context.PackingListEntries.AddRange(entries);
            return Task.CompletedTask;
        }

        public Task UpdateEntryAsync(PackingListEntry entry)
        {
            context.PackingListEntries.Update(entry);
            return Task.CompletedTask;
        }

        public Task UpdateEntriesRangeAsync(IEnumerable<PackingListEntry> entries)
        {
            context.PackingListEntries.UpdateRange(entries);
            return Task.CompletedTask;
        }

        public Task RemoveEntriesRangeAsync(IEnumerable<PackingListEntry> entries)
        {
            context.PackingListEntries.RemoveRange(entries);
            return Task.CompletedTask;
        }

        public async Task<string> DeleteEntryAsync(int entryId)
        {
            var entry = await context.PackingListEntries
                .FindAsync(entryId)
                .ConfigureAwait(false) ?? throw new PackingListEntryNotFoundException($"Cannot delete packing list entry with ID:{entryId}. Entry does not exist.");

            var name = entry.DisplayName;
            context.PackingListEntries.Remove(entry);
            return name;
        }

        // =================================================================
        // CONTAINERS
        // =================================================================
        public async Task<List<PackingContainer>> GetContainersByPackingListIdAsync(int packingListId)
        {
            return await context.PackingContainers
                .AsNoTracking()
                .Where(container => container.PackingListId == packingListId)
                .Include(container => container.StorageContainer)
                .Include(container => container.ParentPackingContainer)
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public async Task<PackingContainer?> GetContainerByIdAsync(int containerId)
        {
            return await context.PackingContainers
                .AsNoTracking()
                .Include(container => container.StorageContainer)
                .FirstOrDefaultAsync(container => container.Id == containerId)
                .ConfigureAwait(false);
        }

        public async Task<PackingContainer?> GetContainerWithTrackingByIdAsync(int containerId)
        {
            return await context.PackingContainers
                .FirstOrDefaultAsync(container => container.Id == containerId)
                .ConfigureAwait(false);
        }

        public async Task<List<PackingContainer>> GetContainerDescendantsWithTrackingByPathAsync(string pathPrefix)
        {
            return await context.PackingContainers
                .Where(container => container.Path.StartsWith(pathPrefix))
                .ToListAsync()
                .ConfigureAwait(false);
        }

        public Task<PackingContainer> AddContainerAsync(PackingContainer container)
        {
            context.PackingContainers.Add(container);
            return Task.FromResult(container);
        }

        public Task UpdateContainerAsync(PackingContainer container)
        {
            context.PackingContainers.Update(container);
            return Task.CompletedTask;
        }

        public async Task<string> DeleteContainerAsync(int containerId)
        {
            var container = await context.PackingContainers
                .FindAsync(containerId)
                .ConfigureAwait(false) ?? throw new PackingContainerNotFoundException($"Cannot delete packing container with ID:{containerId}. Container does not exist.");

            var name = container.DisplayName;
            context.PackingContainers.Remove(container);
            return name;
        }
    }
}
