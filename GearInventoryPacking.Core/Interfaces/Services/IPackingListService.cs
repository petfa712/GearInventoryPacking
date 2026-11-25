using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Packing;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IPackingListService
    {
        // =================================================================
        // LISTS AND TEMPLATES
        // =================================================================
        Task<List<PackingList>> GetAllPackingListsAsync();
        Task<PackingList> GetPackingListByIdAsync(int packingListId);
        Task<PackingList> CreatePackingListAsync(string name, PackingListStatus status);
        Task<PackingList> CreatePackingListFromTemplateAsync(int templateId, string newListName);
        Task AdvanceStatusAsync(int packingListId, PackingListStatus newStatus);
        Task DeletePackingListAsync(int packingListId);

        // =================================================================
        // STEP 1: SELECT
        // =================================================================
        Task ReplaceEntriesAsync(int packingListId, IEnumerable<PackingEntrySelectionDTO> selectedEntries);

        // =================================================================
        // STEP 2: GATHER
        // =================================================================
        Task BeginGatheringAsync(int packingListId, int packingSpotLocationId);
        Task MarkEntryGatheredAsync(int entryId);

        // =================================================================
        // STEP 3: PACK
        // =================================================================
        Task<PackingContainer> AddPackingContainerAsync(int packingListId, string displayName, int? parentPackingContainerId, int? storageContainerId);
        Task MovePackingContainerAsync(int packingContainerId, int? newParentPackingContainerId);
        Task PlaceEntryInContainerAsync(int entryId, int? packingContainerId);
        Task SetEntryPackedAsync(int entryId, bool isPacked);
        Task SetContainerPackedAsync(int packingContainerId, bool isPacked);
        Task RemoveEntryAsync(int entryId);
        Task RemovePackingContainerAsync(int packingContainerId);

        // =================================================================
        // STEP 4: RETURN
        // =================================================================
        Task MarkEntryReturnedAsync(int entryId);
        Task MarkContainerReturnedAsync(int packingContainerId);
    }
}
