using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Core.Services;
using GearInventoryPacking.UI.BaseViewModels;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Inventory.Containers
{
    public partial class ContainerSelectionViewModel : BaseListViewModel<StorageContainer>
    {
        private readonly IStorageContainerService containerService;

        [ObservableProperty]
        private ObservableCollection<StorageContainer> filteredContainers = new();
        private readonly List<StorageContainer> allContainers = new();
        protected override ObservableCollection<StorageContainer> FilteredItemsTarget
        {
            get => FilteredContainers;
            set => FilteredContainers = value;
        }
        protected override List<StorageContainer> AllItemsTarget => allContainers;

        public ContainerSelectionViewModel(
            IStorageContainerService containerService,
            ILogger<ContainerSelectionViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService)
            : base(logger, dialogService, navigationService, notificationService)
        {
            this.containerService = containerService;
            EmptyStateMessage = "No containers found matching your search.";
        }

        protected override bool FilterCriterion(StorageContainer container, string normalizedSearchTerm)
        {
            if (string.IsNullOrWhiteSpace(normalizedSearchTerm)) return true;

            return container.Name
                .Contains(normalizedSearchTerm, StringComparison.OrdinalIgnoreCase)
                   || (container.Description != null && container.Description.Contains(normalizedSearchTerm, StringComparison.OrdinalIgnoreCase));
        }

        public override async Task OnAppearingAsync()
        {
            await SafeExecuteAsync(async () =>
            {
                var containers = await containerService.GetContainerListAsync();

                var comparer = new NaturalStringComparer();

                var sortedContainers = containers
                    .OrderBy(c => c.Name, comparer)
                    .ToList();

                SetData(containers, container => container.Name, new NaturalStringComparer());
            }, "Failed to load containers");
        }

        [RelayCommand]
        private async Task SelectContainer(StorageContainer container)
        {
            if (container == null) return;

            await NavigationService.GoBackWithSelectedContainerAsync(container.Id);
        }

        [RelayCommand]
        private async Task Cancel()
        {
            await NavigationService.GoBackAsync();
        }
    }
}