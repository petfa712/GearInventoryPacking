using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;

namespace GearInventoryPacking.Presentation.Components
{
    public partial class ContainerPickerViewModel(
        IStorageContainerService containerService,
        INavigationService navigationService) : ObservableObject
    {
        private readonly IStorageContainerService containerService = containerService;
        private readonly INavigationService navigationService = navigationService;
        private int? excludedContainerId;
        private bool isDefaultContainer;

        [ObservableProperty]
        private StorageContainer? selectedContainer;

        [ObservableProperty]
        private string displayText = "None (Top Level)";

        public async Task InitializeAsync(int? initialContainerId, bool isDefaultContainer, int? excludedId = null)
        {
            excludedContainerId = excludedId;
            this.isDefaultContainer = isDefaultContainer;

            if (initialContainerId.HasValue)
            {
                await LoadContainerAsync(initialContainerId.Value);
            }
        }

        [RelayCommand]
        private async Task PickContainer()
        {
            await navigationService.GoToContainerSelectionAsync(isDefaultContainer, excludedContainerId);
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