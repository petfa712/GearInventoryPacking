using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.UI.Components
{
    public partial class ContainerPickerViewModel : ObservableObject
    {
        private readonly IStorageContainerService containerService;
        private readonly INavigationService navigationService;
        private int? excludedContainerId;

        [ObservableProperty]
        private StorageContainer? selectedContainer;

        [ObservableProperty]
        private string displayText = "None (Top Level)";

        public ContainerPickerViewModel(
            IStorageContainerService containerService,
            INavigationService navigationService)
        {
            this.containerService = containerService;
            this.navigationService = navigationService;
        }

        public async Task InitializeAsync(int? initialContainerId, int? excludedId = null)
        {
            excludedContainerId = excludedId;

            if (initialContainerId.HasValue)
            {
                await LoadContainerAsync(initialContainerId.Value);
            }
        }

        [RelayCommand]
        private async Task PickContainer()
        {
            await navigationService.GoToContainerSelectionAsync(excludedContainerId);
        }

        [RelayCommand]
        private void ClearSelection()
        {
            SelectedContainer = null;
        }

        public async Task HandleSelectionReturnAsync(int containerId)
        {
            await LoadContainerAsync(containerId);
        }

        private async Task LoadContainerAsync(int id)
        {
            var container = await containerService.GetStorageContainerByIdAsync(id);
            if (container != null)
            {
                SelectedContainer = container;
            }
        }

        partial void OnSelectedContainerChanged(StorageContainer? value)
        {
            DisplayText = value?.Name ?? "None (Top Level)";
        }
    }
}