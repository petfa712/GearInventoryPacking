using GearInventoryPacking.UI.Inventory.Locations;
using GearInventoryPacking.UI.Inventory.Containers;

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
        private const string KeyId = "id";
        private const string KeyIsEditing = "edit";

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

        public Task GoToMoveContainerAsync(int containerId)
        {
            throw new NotImplementedException();
        }

        public async Task GoBackAsync()
        {
            await Shell.Current.GoToAsync("..");
        }


        private async Task NavigateInternalAsync(string route, int? entityId = null, bool forceEdit = false)
        {
            if (entityId == null)
            {
                await Shell.Current.GoToAsync(route);
                return;
            }

            var parameters = new Dictionary<string, object>
        {
            { KeyId, entityId },
            { KeyIsEditing, forceEdit }
        };
            await Shell.Current.GoToAsync(route, parameters);

            //await Shell.Current.GoToAsync($"{route}?id={id}&edit={startInEditMode}");
        }
    }
}
