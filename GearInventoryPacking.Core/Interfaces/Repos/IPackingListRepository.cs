using GearInventoryPacking.Core.Domain.Packing;

namespace GearInventoryPacking.Core.Interfaces.Repos
{
    public interface IPackingListRepository
    {
        // =================================================================
        // PACKING LISTS
        // =================================================================
        Task<List<PackingList>> GetAllPackingListsAsync();
        Task<PackingList?> GetPackingListByIdAsync(int packingListId);
        Task<PackingList?> GetPackingListWithTrackingByIdAsync(int packingListId);
        Task<PackingList> AddPackingListAsync(PackingList packingList);
        Task UpdatePackingListAsync(PackingList packingList);
        Task<string> DeletePackingListAsync(int packingListId);

        // =================================================================
        // ENTRIES
        // =================================================================
        Task<List<PackingListEntry>> GetEntriesByPackingListIdAsync(int packingListId);
        Task<List<PackingListEntry>> GetEntriesWithTrackingByPackingListIdAsync(int packingListId);
        Task<PackingListEntry?> GetEntryWithTrackingByIdAsync(int entryId);
        Task<PackingListEntry> AddEntryAsync(PackingListEntry entry);
        Task AddEntriesRangeAsync(IEnumerable<PackingListEntry> entries);
        Task UpdateEntryAsync(PackingListEntry entry);
        Task UpdateEntriesRangeAsync(IEnumerable<PackingListEntry> entries);
        Task RemoveEntriesRangeAsync(IEnumerable<PackingListEntry> entries);
        Task<string> DeleteEntryAsync(int entryId);

        // =================================================================
        // CONTAINERS
        // =================================================================
        Task<List<PackingContainer>> GetContainersByPackingListIdAsync(int packingListId);
        Task<PackingContainer?> GetContainerByIdAsync(int containerId);
        Task<PackingContainer?> GetContainerWithTrackingByIdAsync(int containerId);
        Task<List<PackingContainer>> GetContainerDescendantsWithTrackingByPathAsync(string pathPrefix);
        Task<PackingContainer> AddContainerAsync(PackingContainer container);
        Task UpdateContainerAsync(PackingContainer container);
        Task<string> DeleteContainerAsync(int containerId);
    }
}
