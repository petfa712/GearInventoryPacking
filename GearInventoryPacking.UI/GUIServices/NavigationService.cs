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
            await NavigateInternalAsync(RouteLocationsDetail, NewItemId, StartInEditMode);
        }

        public async Task GoToViewLocationAsync(int locationId)
        {
            await NavigateInternalAsync(RouteLocationsDetail, locationId, StartInViewMode);
        }

        public async Task GoToEditLocationAsync(int locationId)
        {
            await NavigateInternalAsync(RouteLocationsDetail, locationId, StartInEditMode);
        }
        public async Task GoToContainerListAsync()
        {
            await NavigateInternalAsync(RouteContainersList);
        }

        public async Task GoToAddNewContainerAsync(int? parentLocationId = null)
        {
            await NavigateInternalAsync(RouteContainersDetail, NewItemId, StartInEditMode);
        }

        public async Task GoToViewContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteContainersDetail, containerId, StartInViewMode);
        }

        public async Task GoToEditContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteContainersDetail, containerId, StartInEditMode);
        }

        public async Task GoToContainerSelectionAsync()
        {
            await NavigateInternalAsync(RouteContainerSelection);
        }

        public async Task GoToMoveContainerAsync(int containerId)
        {
            await NavigateInternalAsync(RouteMoveContentModal, containerId, InventoryContentType.Container);
        }
        public async Task GoBackAsync()
        {
            await GoBackInternalAsync();
        }
        public async Task GoBackWithSelectedContainerAsync(int containerId)
        {
            

            await GoBackInternalAsync(containerId);
        }

        private async Task GoBackInternalAsync()
        {
                await Shell.Current.GoToAsync("..");
        }

        private async Task GoBackInternalAsync(int containerId)
        {
            var navigationParams = new Dictionary<string, object>
            {
                { NavigationKeys.ParentContainerId, containerId },
                { NavigationKeys.StartEditing, true }
                
            };

            await Shell.Current.GoToAsync("..", navigationParams);
            
        }
        private async Task NavigateInternalAsync(string route)
        {
                await Shell.Current.GoToAsync(route);
                return;
        }

        private async Task NavigateInternalAsync(string route, int entityId, bool forceEdit)
        {

            var parameters = new Dictionary<string, object>
        {
            { NavigationKeys.EntityId, entityId },
            { NavigationKeys.StartEditing, forceEdit }
        };
            await Shell.Current.GoToAsync(route, parameters);
        }

        private async Task NavigateInternalAsync(string route, int entityId, InventoryContentType contentType)
        {

            var parameters = new Dictionary<string, object>
        {
            { NavigationKeys.EntityId, entityId },
            { NavigationKeys.ContentType, contentType }
        };
            await Shell.Current.GoToAsync(route, parameters);
        }
    }
}
