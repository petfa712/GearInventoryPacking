using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.UI.GUIServices;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Inventory.Locations
{
    public partial class LocationsListViewModel(IStorageLocationService locationService,
        ILogger<LocationsListViewModel> logger,
        IDialogService dialogService,
        INavigationService navigationService,
        INotificationService notificationService) : BaseListViewModel<StorageLocation>(logger, dialogService, navigationService, notificationService)
    {
        private readonly IStorageLocationService locationService = locationService;
        [ObservableProperty]
        private ObservableCollection<StorageLocation> filteredLocations = [];
        protected override ObservableCollection<StorageLocation> FilteredItemsTarget
        {
        get => FilteredLocations;
        set => FilteredLocations = value;
        }

        private readonly List<StorageLocation> allLocations = [];
        protected override List<StorageLocation> AllItemsTarget => allLocations;

        [RelayCommand]
        public async Task LoadLocations()
        {
            var success = await SafeExecuteAsync(async () =>
            {
                Logger.LogInformation("Loading locations...");
                var locationList = await locationService.GetFreshLocationListAsync();
                EmptyStateMessage = UserMessages.GetEmptyStateMessage("locations", locationList.Count);

                    SetData(locationList, x => x.Name);
                    Logger.LogInformation("Loaded {locationList.Count} locations.", locationList.Count);           
            }, 
            "Failed to load locations");

            if(!success) await GoBack();
        }

        protected override bool FilterCriterion(StorageLocation location, string searchTerm)
        {
            return location.Name.Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase) ||
                   (location.Description != null && 
                   location.Description.Contains(searchTerm, StringComparison.CurrentCultureIgnoreCase));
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

            Logger.LogInformation("Deleting location {location.Name} with ID: {location.Id}.", location.Name, location.Id);
            await DeleteEntityAsync(location,
                location.Name,
                location.Id,
                locationService.DoesLocationHaveContent,
                async (loc) => await locationService.DeleteLocationAsync(loc.Id),
                onSuccess: () =>
                {
                    allLocations.Remove(location);
                    ApplyFilter();
                    Logger.LogInformation("Deleted location {location.Name} with ID: {location.Id}.", location.Name, location.Id);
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