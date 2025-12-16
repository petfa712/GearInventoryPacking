using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Core.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.UI.GUIServices;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Inventory.Locations
{
    public partial class LocationsListViewModel : BaseListViewModel<StorageLocation>
    {
        private readonly IStorageLocationsService locationService;
        [ObservableProperty]
        private ObservableCollection<StorageLocation> filteredLocations = [];
        protected override ObservableCollection<StorageLocation> FilteredItemsTarget
        {
        get => FilteredLocations;
        set => FilteredLocations = value;
        }

        private List<StorageLocation> allLocations = [];
        protected override List<StorageLocation> AllItemsTarget => allLocations;

        public LocationsListViewModel(IStorageLocationsService locationService,
            ILogger<LocationsListViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService)
        : base(logger, dialogService, navigationService, notificationService)
        {
            this.locationService = locationService;
        }

        [RelayCommand]
        public async Task LoadLocations()
        {
            var success = await SafeExecuteAsync(async () =>
            {
                Logger.LogInformation("Loading locations...");
                var locationList = await locationService.GetLocationListAsync();
                EmptyStateMessage = UserMessages.GetEmptyStateMessage("locations", locationList.Count);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    SetData(locationList, x => x.Name);
                    Logger.LogInformation($"Loaded {locationList.Count} locations.");
                });

            }, 
            "Failed to load locations");

            if(!success) await GoBack();
        }

        protected override bool FilterCriterion(StorageLocation location, string searchTerm)
        {
            return location.Name.ToLower().Contains(searchTerm) ||
                   (location.Description != null && location.Description.ToLower().Contains(searchTerm));
        }

        protected override string? EvaluateException(Exception ex)
        {
            if (ex is CannotDeleteLocationException)
            {
                return ex.Message;
            }

            return null;
        }

        [RelayCommand]
        private async Task DeleteLocation(StorageLocation location)
        {
            if (location == null) return;

            Logger.LogInformation($"Deleting location {location.Name} with ID: {location.Id}.");
            await DeleteEntityAsync(location,
                location.Name,
                location.Id,
                locationService.DoesLocationHaveContent,
                async (loc) => await locationService.DeleteLocationAsync(loc.Id),
                onSuccess: () =>
                {
                    allLocations.Remove(location);
                    ApplyFilter();
                    Logger.LogInformation($"Deleted location {location.Name} with ID: {location.Id}.");
                });
        }

        [RelayCommand]
        private async Task GoToAddLocation()
        {
            await NavigationService.GoToAddNewLocationAsync();
        }

        [RelayCommand]
        private async Task GoToLocationDetails(StorageLocation location)
        {
            if (location == null) return;
            await NavigationService.GoToViewLocationAsync(location.Id);
        }

        [RelayCommand]
        private async Task GoToEditLocation(StorageLocation location)
        {
            if (location == null) return;
            await NavigationService.GoToEditLocationAsync(location.Id);
        }
    }
}