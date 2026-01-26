using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.UI.Helpers;
using GearInventoryPacking.Core.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.UI.Inventory.Containers
{
    public partial class ContainersListViewModel : BaseListViewModel<StorageContainer>
    {
        private readonly IStorageContainerService containerService;

        [ObservableProperty]
        private ObservableCollection<StorageContainer> filteredContainers = [];
        protected override ObservableCollection<StorageContainer> FilteredItemsTarget
        {
            get => FilteredContainers;
            set => FilteredContainers = value;
        }

        private readonly List<StorageContainer> allContainers = [];
        protected override List<StorageContainer> AllItemsTarget => allContainers;

        public ContainersListViewModel(IStorageContainerService containerService,
            ILogger<ContainersListViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService) :
            base(logger, dialogService, navigationService, notificationService)
        {
            this.containerService = containerService ?? throw new ArgumentNullException(nameof(containerService));
        }

        public override async Task OnAppearingAsync()
        {
            await base.OnAppearingAsync();

            await LoadContainersCommand.ExecuteAsync(null);
        }

        [RelayCommand]
        private async Task LoadContainers()
        {
            await SafeExecuteAsync(async () =>
            {
                Logger.LogInformation("Loading containers...");

                var containerList = await containerService.GetFreshContainerListAsync();

                EmptyStateMessage = UserMessages.GetEmptyStateMessage("containers", containerList.Count);

                SetData(containerList, x => x.Name, new NaturalStringComparer());

                Logger.LogInformation($"Loaded {containerList.Count} containers.");

            }, "Failed to load containers.");
        }

        [RelayCommand]
        private async Task DeleteContainer(StorageContainer container)
        {
            if (container == null) return;
            var containerId = container.Id;

            await DeleteEntityAsync(
                container.Name,
                containerId,
                InventoryContentType.Container.GetDescription(),
                id => containerService.DoesContainerHaveContentAsync(id),
                id => containerService.DeleteContainerAsync(id),
                onSuccess: () =>
                {
                    allContainers.Remove(container);
                    ApplyFilter();
                });
        }

        protected override bool FilterCriterion(StorageContainer container, string searchTerms)
        {
            if (string.IsNullOrWhiteSpace(searchTerms)) return true;

            bool nameMatch = container.Name.Contains(searchTerms, StringComparison.OrdinalIgnoreCase);

            bool descMatch = container.Description != null &&
                             container.Description.Contains(searchTerms, StringComparison.OrdinalIgnoreCase);

            bool tagMatch = container.ContainerTags != null &&
                            container.ContainerTags.Any(ct => ct.Tag.Name.Contains(searchTerms, StringComparison.OrdinalIgnoreCase));

            return nameMatch || descMatch || tagMatch;
        }

        protected override string? EvaluateException(Exception ex)
        {
            if (ex is CannotDeleteContainerException)
            {
                return ex.Message;
            }

            return null;
        }

        [RelayCommand]
        private async Task GoToAddContainer()
        {
            await NavigationService.GoToAddNewContainerAsync();
        }

        [RelayCommand]
        private async Task GoToEditContainer(StorageContainer container)
        {
            if (container == null) return;
            await NavigationService.GoToEditContainerAsync(container.Id);
        }

        [RelayCommand]
        private async Task GoToViewContainer(StorageContainer container)
        {
            if (container == null) return;
            await NavigationService.GoToViewContainerAsync(container.Id);
        }

        [RelayCommand]
        private async Task MoveContainer(StorageContainer container)
        {
            if(container  == null) return;
            await NavigationService.GoToMoveContainerAsync(container.Id);
        }
    }
}