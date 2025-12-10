using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.GUIServices;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Devices.Sensors;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace GearInventoryPacking.UI.Inventory.Containers
{
    public partial class ContainersListViewModel : ObservableObject
    {
        private readonly List<StorageContainer> allContainers = [];
        private readonly IDispatcherTimer? debounceTimer;
        private readonly IStorageContainerService containerService;
        private readonly ILogger<ContainersListViewModel> logger;

        [ObservableProperty]
        private ObservableCollection<StorageContainer> filteredContainers = [];
        [ObservableProperty]
        private bool isBusy = false;
        [ObservableProperty]
        private string searchText = string.Empty;

        public ContainersListViewModel(IStorageContainerService containerService,
            ILogger<ContainersListViewModel> logger,
            IDebounceService debouncerService)
        {
            this.containerService = containerService ?? throw new ArgumentNullException(nameof(containerService));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            debounceTimer = debouncerService.CreateSyncDebounceTimer(TimeSpan.FromMilliseconds(250), ApplyFilter);
            int todo;
        }

        partial void OnSearchTextChanged(string value)
        {
            debounceTimer?.Stop();
            ApplyFilter();
            debounceTimer?.Start();
        }

        [RelayCommand]
        private async Task DeleteContainer(StorageContainer container)
        {
            if (container == null) return;
            else if (await containerService.GetContainerContentCount(container.Id) == 0)
            {
                await Shell.Current.DisplayAlert(
                "Cannot delete",
                $"The container {container.Name} still has contents.",
                "OK");
                return;
            }
            bool confirm = await Shell.Current.DisplayAlert(
                "Confirm delete",
                $"Are you sure you want to delete {container.Name}?",
                "Yes", "No");

            if (confirm)
            {
                try
                {
                    logger.LogInformation($"Attempting to delete a container {container.Name} with ID: {container.Id}");
                    await containerService.DeleteContainerAsync(container.Id);
                    await LoadContainers();
                }
                catch (CannotDeleteContainerException ex)
                {
                    await Shell.Current.DisplayAlert("Cannot Delete", ex.Message, "OK");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, $"Failed to delete container ID {container.Id}");
                    await Shell.Current.DisplayAlert("Error", "An unexpected error occured during deletion.", "OK");
                }
            }
        }

        [RelayCommand]
        private async Task GoBack()
        {
            await Shell.Current.GoToAsync("..");
        }
        [RelayCommand]
        private async Task GoToAddContainer()
        {
            //await Shell.Current.GoToAsync($"{nameof(ContainersDetailPage)}?id={0}");
            int todo;
        }
        [RelayCommand]
        private void GoToEditContainer()
        {
            int todo;
        }

        [RelayCommand]
        private async Task LoadContainers()
        {
            if (IsBusy) return;

            logger.LogInformation("Starting to load all storage containers.");
            try
            {
                IsBusy = true;
                var containersList = await containerService.GetContainerListAsync();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    allContainers.Clear();
                    foreach (var container in containersList)
                    {
                        allContainers.Add(container);
                        ApplyFilter();
                    }
                });
                logger.LogInformation($"Successfully loaded {containersList.Count} containers.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to load containers.");
                await Shell.Current.DisplayAlert("Error", "Failed to load containers: " + ex.Message, "OK");
            }
            finally { IsBusy = false; }
        }
        private void ApplyFilter()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                FilteredContainers = new ObservableCollection<StorageContainer>(allContainers);
            }

            var searchTerms = SearchText.Trim().ToLower();

            var filteredList = allContainers
                .Where(container => container.Name.ToLower().Contains(searchTerms) ||
                (container.Description != null && container.Description.ToLower().Contains(searchTerms)))
                .ToList();

            FilteredContainers = new ObservableCollection<StorageContainer>(filteredList);
        }

    }
}
