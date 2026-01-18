using GearInventoryPacking.UI.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.UI.GUIServices
{
    public class NavigationService : INavigationService
    {
        private const int NewItemId = 0;
        private const bool StartInEditMode = true;
        private const bool StartInViewMode = false;
        private const string RouteBack = "..";
        private const string RouteLocationsDetail = "LocationsDetailPage";
        private const string RouteContainersDetail = "ContainersDetailPage";
        private const string RouteLocationsList = "LocationsListPage";
        private const string RouteContainersList = "ContainersListPage";
        private const string RouteContainerSelection = "ContainerSelectionPage";
        private const string RouteMoveContentModal = "MoveContentPage";
        private const string RouteBringContentHere = "InventorySelectionPage";
        private const string RouteItemList = "ItemsListPage";
        private const string RouteItemDetail = "ItemDetailPage";
        private const string RouteInventoryMenu = "//InventoryMenuView";


        public async Task GoToInventoryMenuAsync()
        {
            await NavigateInternalAsync(RouteInventoryMenu);
        }

        public async Task GoToPackingListAsync()
        {

        }

        public async Task GoToSettingsAsync()
        {

        }

        public async Task GoToLocationListAsync()
        {
            await NavigateInternalAsync(RouteLocationsList);
        }

        public async Task GoToAddNewLocationAsync()
        {
            await NavigateInternalAsync(RouteLocationsDetail, entityId: NewItemId, startEditing: StartInEditMode);
        }

        public async Task GoToViewLocationAsync(int locationId)
        {
            await NavigateInternalAsync(RouteLocationsDetail, entityId: locationId, startEditing: StartInViewMode);
        }

        public async Task GoToEditLocationAsync(int locationId)
        {
            await NavigateInternalAsync(RouteLocationsDetail, entityId: locationId, startEditing: StartInEditMode);
        }
        public async Task GoToContainerListAsync()
        {
            await NavigateInternalAsync(RouteContainersList);
        }

        public async Task GoToItemListAsync()
        {
            await NavigateInternalAsync(RouteItemList);
        }

        public async Task GoToAddNewContainerAsync(int? parentId = null, InventoryContentType? contentType = null)
        {
            if (parentId == null || contentType == null)
            {
                await NavigateInternalAsync(RouteContainersDetail, entityId: NewItemId, startEditing: StartInEditMode);
            }
            else if (contentType == InventoryContentType.Container)
            {
                await NavigateInternalAsync(RouteContainersDetail, entityId: NewItemId, parentContainerId: parentId, startEditing: StartInEditMode);
            }
            else if (contentType == InventoryContentType.Location)
            {
                await NavigateInternalAsync(RouteContainersDetail, entityId: NewItemId, parentLocationId: parentId, startEditing: StartInEditMode);
            }
        }

        public async Task GoToAddNewItemAsync(int? parentId = null, InventoryContentType? contentType = null)
        {
            if (parentId == null || contentType == null)
            {
                await NavigateInternalAsync(RouteItemDetail, entityId: NewItemId, startEditing: StartInEditMode);
            }
            else if (contentType == InventoryContentType.Container)
            {
                await NavigateInternalAsync(RouteItemDetail, entityId: NewItemId, parentContainerId: parentId, startEditing: StartInEditMode);
            }
            else if (contentType == InventoryContentType.Location)
            {
                await NavigateInternalAsync(RouteItemDetail, entityId: NewItemId, parentLocationId: parentId, startEditing: StartInEditMode);
            }
        }

        public async Task GoToViewContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteContainersDetail, entityId: containerId, startEditing: StartInViewMode);
        }

        public async Task GoToEditContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteContainersDetail, entityId: containerId, startEditing: StartInEditMode);
        }

        public async Task GoToViewItemAsync(int itemId)
        {
            await NavigateInternalAsync(RouteItemDetail, entityId: itemId, startEditing: StartInViewMode);
        }

        public async Task GoToEditItemAsync(int itemId)
        {
            await NavigateInternalAsync(RouteItemDetail, entityId: itemId, startEditing: StartInEditMode);
        }

        public async Task GoToContainerSelectionAsync(int? excludedContainerId = null)
        {
            await NavigateInternalAsync(RouteContainerSelection, entityId: excludedContainerId);
        }

        public async Task GoToAddItem(int parentId, InventoryContentType contentType)
        {
            if (contentType == InventoryContentType.Container)
            {
                //implement later
            }
            else if (contentType == InventoryContentType.Location)
            {
                //implement later
            }
        }

        public async Task GoToContentDetailsAsync(int contentId, InventoryContentType contentType)
        {
            if (contentType == InventoryContentType.Container)
            {
                await GoToViewContainerAsync(contentId);
            }
            else if (contentType == InventoryContentType.Item)
            {
                await GoToViewItemAsync(contentId);
            }
        }

        public async Task GoToMoveContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteMoveContentModal, entityId: containerId, contentType: InventoryContentType.Container);
        }
        public async Task GoToMoveItemAsync(int itemId)
        {
            await NavigateInternalAsync(RouteMoveContentModal, entityId: itemId, contentType: InventoryContentType.Item);
        }

        public async Task GoToMoveContentAsync(int entityId,  InventoryContentType contentType)
        {
            await NavigateInternalAsync(RouteMoveContentModal, entityId: entityId, contentType: contentType);
        }

        public async Task GoToBringContentHereAsync(int parentId, InventoryContentType parentContentType)
        {
            if(parentContentType == InventoryContentType.Container)
            {
                await NavigateInternalAsync(RouteBringContentHere, parentContainerId: parentId);
            }
            else if(parentContentType == InventoryContentType.Location)
            {
                await NavigateInternalAsync(RouteBringContentHere, parentLocationId: parentId);
            }
        }

        public async Task GoBackAsync()
        {
            await NavigateInternalAsync(RouteBack);
        }
        public async Task GoBackWithSelectedContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteBack, parentContainerId: containerId, startEditing: true);
        }

        private async Task NavigateInternalAsync(string route, int? entityId = null, int? parentContainerId = null, int? parentLocationId = null, InventoryContentType ? contentType = null, bool? startEditing = null)
        {
            var parameters = new Dictionary<string, object>();

            if(entityId.HasValue) parameters.Add(NavigationKeys.EntityId, entityId.Value);
            if(contentType.HasValue) parameters.Add(NavigationKeys.ContentType, contentType.Value);
            if (startEditing.HasValue) parameters.Add(NavigationKeys.StartEditing, startEditing.Value);
            if(parentContainerId.HasValue) parameters.Add(NavigationKeys.ParentContainerId, parentContainerId.Value);
            if(parentLocationId.HasValue) parameters.Add(NavigationKeys.ParentLocationId, parentLocationId.Value);

            await Shell.Current.GoToAsync(route, parameters);
        }
    }
}
