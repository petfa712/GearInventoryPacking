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
        Task GoToAddNewContainerAsync(int? parentLocationId = null); // Intent: Add container TO a location
        Task GoToViewContainerAsync(int containerId);
        Task GoToEditContainerAsync(int containerId);
        Task GoToMoveContainerAsync(int containerId);
        Task GoToContainerSelectionAsync(int? excludedContainerId = null);


        // --- Universal Back ---
        Task GoBackAsync();
        Task GoBackWithSelectedContainerAsync(int containerId);
        Task GoToMoveContentAsync(int entityId, InventoryContentType contentType);
        Task GoToContentDetailsAsync(int contentId, InventoryContentType contentType);
    }
}