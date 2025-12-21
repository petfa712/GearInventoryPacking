using GearInventoryPacking.UI.Inventory.Locations;
using GearInventoryPacking.UI.Inventory.Containers;
using System.ComponentModel;
using GearInventoryPacking.UI.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using System.Net.Mime;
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

        public async Task GoToAddNewContainerAsync(int? parentLocationId = null)
        {
            await NavigateInternalAsync(RouteContainersDetail, NewItemId, startEditing: StartInEditMode);
        }

        public async Task GoToViewContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteContainersDetail, entityId: containerId, startEditing: StartInViewMode);
        }

        public async Task GoToEditContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteContainersDetail, entityId: containerId, startEditing: StartInEditMode);
        }

        public async Task GoToContainerSelectionAsync(int? excludedContainerId = null)
        {
            await NavigateInternalAsync(RouteContainerSelection, entityId: excludedContainerId);
        }

        //public async Task GoToAddContentAsync(int contentId, InventoryContentType contentType, InventoryContentType parentContentType, int parentId)
        //{
        //    if(contentType == InventoryContentType.Container)
        //    {
        //        NavigateInternalAsync(RouteContainersDetail, entityId: contentId, contentType: contentType, parentContentType: parentContentType, parentId: parentId, StartInEditMode: true);
        //    }
        //}

        public async Task GoToContentDetailsAsync(int contentId, InventoryContentType contentType)
        {
            if (contentType == InventoryContentType.Container)
            {
                await GoToViewContainerAsync(contentId);
            }
            else if (contentType == InventoryContentType.Item)
            {
                //when the item detail page is created
            }
        }

        public async Task GoToMoveContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteMoveContentModal, entityId: containerId, contentType: InventoryContentType.Container);
        }
        public async Task GoToMoveContentAsync(int entityId,  InventoryContentType contentType)
        {
            await NavigateInternalAsync(RouteMoveContentModal, entityId: entityId, contentType: contentType);
        }

        public async Task GoBackAsync()
        {
            await NavigateInternalAsync(RouteBack);
        }
        public async Task GoBackWithSelectedContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteBack, parentContainerId: containerId, startEditing: true);
        }


        private async Task NavigateInternalAsync(string route, int? entityId = null, int? parentContainerId = null, InventoryContentType ? contentType = null, InventoryContentType? parentContentType = null, int? parentId = null, bool? startEditing = null)
        {
            var parameters = new Dictionary<string, object>();

            if(entityId.HasValue) parameters.Add(NavigationKeys.EntityId, entityId.Value);
            if(contentType.HasValue) parameters.Add(NavigationKeys.ContentType, contentType.Value);
            if (startEditing.HasValue) parameters.Add(NavigationKeys.StartEditing, startEditing.Value);
            if(parentContainerId.HasValue) parameters.Add(NavigationKeys.ParentContainerId, parentContainerId.Value);

            await Shell.Current.GoToAsync(route, parameters);
        }
    }
}
