using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Presentation.Services
{
    public interface INavigationService
    {
        // --- Menus ---
        Task GoToInventoryMenuAsync();
        Task GoToPackingListAsync();
        Task GoToGlobalSearchAsync();

        // --- Packing list steps ---
        Task GoToPackingSelectAsync(int packingListId);
        Task GoToPackingGatherAsync(int packingListId);
        Task GoToPackingBagsAsync(int packingListId);
        Task GoToPackingPackAsync(int packingListId);
        Task GoToPackingReturnAsync(int packingListId);

        // --- Locations ---
        Task GoToLocationListAsync();
        Task GoToAddNewLocationAsync();
        Task GoToViewLocationAsync(int locationId);
        Task GoToEditLocationAsync(int locationId);

        // --- Containers ---
        Task GoToContainerListAsync();
        Task GoToViewContainerAsync(int containerId);
        Task GoToEditContainerAsync(int containerId);
        Task GoToMoveContainerAsync(int containerId);
        Task GoToContainerSelectionAsync(bool isDefaultContainer, int? excludedContainerId = null);

        Task GoToAddNewContainerAsync(int? parentId = null, InventoryContentType? contentType = null);

        // --- Content ---
        Task GoToContentDetailsAsync(int contentId, InventoryContentType contentType);
        Task GoToMoveContentAsync(int entityId, InventoryContentType contentType);
        Task GoToBringContentHereAsync(int parentId, InventoryContentType parentContentType);

        // --- Item ---
        Task GoToViewItemAsync(int itemId);
        Task GoToMoveItemAsync(int itemId);
        Task GoToAddNewItemAsync(int? parentId = null, InventoryContentType? contentType = null);
        Task GoToEditItemAsync(int itemId);
        Task GoToItemListAsync();

        // --- Universal Back ---
        Task GoBackAsync();
        Task GoBackWithSelectedContainerAsync(int containerId);
        Task CloseModalAsync();
        Task GoToTagContentAsync(int tagId);
        Task GoToAddTagToContentAsync(int tagId);
    }
}