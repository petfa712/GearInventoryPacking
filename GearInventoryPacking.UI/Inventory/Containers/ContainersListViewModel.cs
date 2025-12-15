using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.BaseViewModels;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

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

        private List<StorageContainer> allContainers = [];
        protected override List<StorageContainer> AllItemsTarget => allContainers;

        public ContainersListViewModel(IStorageContainerService containerService,
            ILogger<ContainersListViewModel> logger, IDialogService dialogService, INotificationService notificationService):
            base(logger, dialogService, notificationService)
        {
            this.containerService = containerService ?? throw new ArgumentNullException(nameof(containerService));
        }

        [RelayCommand]
        private async Task LoadContainers()
        {
            await SafeExecuteAsync( async() =>
            {
                Logger.LogInformation("Loading containers...");
                var containerList = await containerService.GetContainerListAsync();
                EmptyStateMessage = UserMessages.GetEmptyStateMessage("containers", containerList.Count);


                MainThread.BeginInvokeOnMainThread(() =>
                {
                    SetData(containerList, sortSelector: x => x.Name);

                    Logger.LogInformation($"Loaded {containerList.Count} locations.");
                });

            }, "Failed to load containers.");
        }

        [RelayCommand]
        private async Task DeleteContainer(StorageContainer container)
        {
            if (container == null) return;

            await DeleteEntityAsync(
                container,
                container.Name,
                container.Id,
                containerService.DoesContainerHaveContent,
                async (container) => await containerService.DeleteContainerAsync(container.Id),
                onSuccess: () =>
                {
                    allContainers.Remove(container);
                    ApplyFilter();
                });
        }
        protected override bool FilterCriterion(StorageContainer container, string searchTerms)
        {
            return container.Name.ToLower().Contains(searchTerms) ||
                (container.Description != null && container.Description.ToLower().Contains(searchTerms));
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
        private void GoToAddContainer()
        {
            //await Shell.Current.GoToAsync($"{nameof(ContainersDetailPage)}?id={0}");
            int todo;
        }
        [RelayCommand]
        private void GoToEditContainer()
        {
            int todo;
        }

    }
}
