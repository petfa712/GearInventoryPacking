using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface INavigationService
    {
        Task GoToLocationListAsync();
        Task GoToAddNewLocationAsync();
        Task GoToViewLocationAsync(int locationId);
        Task GoToEditLocationAsync(int locationId);

        // --- Containers ---
        Task GoToContainerListAsync();
        Task GoToViewContainerAsync(int containerId);
        Task GoToEditContainerAsync(int containerId);
        Task GoToMoveContainerAsync(int containerId);
        Task GoToContainerSelectionAsync(int? excludedContainerId = null);

        Task GoToAddNewContainerAsync(int? parentId = null, InventoryContentType? contentType = null);

        // --- Content ---
        Task GoToContentDetailsAsync(int contentId, InventoryContentType contentType);
        Task GoToMoveContentAsync(int entityId, InventoryContentType contentType);
        Task GoToBringContentHereAsync(int parentId, InventoryContentType parentContentType);



        // --- Universal Back ---
        Task GoBackAsync();
        Task GoBackWithSelectedContainerAsync(int containerId);
        Task GoToViewItemAsync(int itemId);
        Task GoToMoveItemAsync(int itemId);
        Task GoToAddNewItemAsync(int? parentId = null, InventoryContentType? contentType = null);
        Task GoToEditItemAsync(int itemId);
        Task GoToItemListAsync();
        Task GoToInventoryMenuAsync();
        Task GoToPackingListAsync();
        Task GoToSettingsAsync();
    }
}