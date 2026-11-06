using GearInventoryPacking.UI.Helpers;
using GearInventoryPacking.Presentation.Services;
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
        private const string RouteInventoryMenu = "//InventoryMenu";
        private const string RouteInventorySearch = "GlobalSearchPage";
        private const string RouteTagContent = "TagContentPage";
        private const string RouteAddTagToGear = "AddTagToGearPage";
        private const string RoutePackingMenu = "//PackingMenu";
        private const string RoutePackingSelect = "PackingSelectPage";
        private const string RoutePackingGather = "PackingGatherPage";
        private const string RoutePackingBags = "PackingBagsPage";
        private const string RoutePackingPack = "PackingPackPage";
        private const string RoutePackingReturn = "PackingReturnPage";

        // --- Menus ----
        public async Task GoToInventoryMenuAsync()
        {
            await NavigateInternalAsync(RouteInventoryMenu);
        }

        public async Task GoToPackingListAsync()
        {
            await NavigateInternalAsync(RoutePackingMenu);
        }

        public async Task GoToPackingSelectAsync(int packingListId)
        {
            await NavigateInternalAsync(RoutePackingSelect, entityId: packingListId);
        }

        public async Task GoToPackingGatherAsync(int packingListId)
        {
            await NavigateInternalAsync(RoutePackingGather, entityId: packingListId);
        }

        public async Task GoToPackingBagsAsync(int packingListId)
        {
            await NavigateInternalAsync(RoutePackingBags, entityId: packingListId);
        }

        public async Task GoToPackingPackAsync(int packingListId)
        {
            await NavigateInternalAsync(RoutePackingPack, entityId: packingListId);
        }

        public async Task GoToPackingReturnAsync(int packingListId)
        {
            await NavigateInternalAsync(RoutePackingReturn, entityId: packingListId);
        }

        public async Task GoToGlobalSearchAsync()
        {
            await NavigateInternalAsync(RouteInventorySearch);
        }

        // --- Locations ---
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

        // --- Containers ---
        public async Task GoToContainerListAsync()
        {
            await NavigateInternalAsync(RouteContainersList);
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

        public async Task GoToViewContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteContainersDetail, entityId: containerId, startEditing: StartInViewMode);
        }

        public async Task GoToEditContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteContainersDetail, entityId: containerId, startEditing: StartInEditMode);
        }

        public async Task GoToContainerSelectionAsync(bool isDefaultContainer, int? excludedContainerId = null)
        {
            await NavigateInternalAsync(RouteContainerSelection, entityId: excludedContainerId, isDefault: isDefaultContainer);
        }


        public async Task GoToMoveContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteMoveContentModal, entityId: containerId, contentType: InventoryContentType.Container);
        }

        // --- Items ---
        public async Task GoToItemListAsync()
        {
            await NavigateInternalAsync(RouteItemList);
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


        public async Task GoToViewItemAsync(int itemId)
        {
            await NavigateInternalAsync(RouteItemDetail, entityId: itemId, startEditing: StartInViewMode);
        }

        public async Task GoToEditItemAsync(int itemId)
        {
            await NavigateInternalAsync(RouteItemDetail, entityId: itemId, startEditing: StartInEditMode);
        }




        public async Task GoToMoveItemAsync(int itemId)
        {
            await NavigateInternalAsync(RouteMoveContentModal, entityId: itemId, contentType: InventoryContentType.Item);
        }

        // --- Contents ---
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

        // --- Tags ---

        public async Task GoToTagContentAsync(int tagId)
        {
            await NavigateInternalAsync(RouteTagContent, entityId: tagId);
        }

        public async Task GoToAddTagToContentAsync(int tagId)
        {
            await NavigateInternalAsync(RouteAddTagToGear, entityId: tagId);
        }

        // --- Back ---
        public async Task GoBackAsync()
        {
            await NavigateInternalAsync(RouteBack);
        }
        public async Task GoBackWithSelectedContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteBack, parentContainerId: containerId, startEditing: true);
        }
        public async Task CloseModalAsync()
        {
            await Shell.Current.Navigation.PopModalAsync();
        }

        // --- Internal ---
#pragma warning disable CA1822 // Mark members as static
        private async Task NavigateInternalAsync(string route, int? entityId = null, int? parentContainerId = null, int? parentLocationId = null, InventoryContentType ? contentType = null, bool? startEditing = null, bool? isDefault = null)
#pragma warning restore CA1822 // Mark members as static
        {
            var parameters = new Dictionary<string, object>();

            if(entityId.HasValue) parameters.Add(NavigationKeys.EntityId, entityId.Value);
            if(contentType.HasValue) parameters.Add(NavigationKeys.ContentType, contentType.Value);
            if (startEditing.HasValue) parameters.Add(NavigationKeys.StartEditing, startEditing.Value);
            if(parentContainerId.HasValue) parameters.Add(NavigationKeys.ParentContainerId, parentContainerId.Value);
            if(parentLocationId.HasValue) parameters.Add(NavigationKeys.ParentLocationId, parentLocationId.Value);
            if(isDefault.HasValue) parameters.Add(NavigationKeys.IsDefault, isDefault.Value);
            //TODO: Introduce logging here
            await Shell.Current.GoToAsync(route, parameters);
        }
    }
}
