using GearInventoryPacking.Presentation.Components;
﻿using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Extensions;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using GearInventoryPacking.Presentation.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.Presentation.Inventory.Locations
{
    public partial class LocationsListViewModel(IStorageLocationService locationService,
        ILogger<LocationsListViewModel> logger,
        IDialogService dialogService,
        INavigationService navigationService,
        INotificationService notificationService,
        IMainThreadDispatcher dispatcher) : BaseListViewModel<StorageLocation>(logger, dialogService, navigationService, notificationService, dispatcher)
    {
        private readonly IStorageLocationService locationService = locationService;
        [ObservableProperty]
        private BulkObservableCollection<StorageLocation> filteredLocations = [];
        protected override BulkObservableCollection<StorageLocation> FilteredItemsTarget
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
                var locationList = await locationService.GetLocationListAsync();
                EmptyStateMessage = UserMessages.GetEmptyStateMessage("locations", locationList.Count);

                    SetData(locationList, x => x.Name, new NaturalStringComparer());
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

            await DeleteEntityAsync(
                location.Name,
                location.Id,
                InventoryContentType.Location.GetDescription(),
                id => locationService.DoesLocationHaveContentAsync(id),
                id => locationService.DeleteLocationAsync(id),
                onSuccess: () =>
                {
                    allLocations.Remove(location);
                    ApplyFilter();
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