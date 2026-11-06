using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using GearInventoryPacking.Presentation.Components;
using GearInventoryPacking.Presentation.Helpers;
using GearInventoryPacking.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Presentation.Packing
{
    // Adding, nesting and removing a packing list's bags (PackingContainers), shared by
    // the Bags step and the Bags tab on the Pack step.
    public abstract partial class BasePackingBagsViewModel(
        IPackingListService packingListService,
        IStorageContainerService containerService,
        ILogger logger,
        IDialogService dialogService,
        INavigationService navigationService,
        INotificationService notificationService,
        IMainThreadDispatcher dispatcher)
        : AppViewModel(logger, dialogService, navigationService, notificationService, dispatcher)
    {
        protected readonly IPackingListService PackingListService = packingListService;

        [ObservableProperty]
        private int packingListId;

        [ObservableProperty]
        private string packingListName = string.Empty;

        [ObservableProperty]
        private BulkObservableCollection<PackingContainerRow> containerRows = [];

        [ObservableProperty]
        private List<PackingContainerOption> parentBagOptions = [];

        [ObservableProperty]
        private List<StorageContainer> availableStorageContainers = [];

        [ObservableProperty]
        private string newContainerName = string.Empty;

        [ObservableProperty]
        private PackingContainerOption? newContainerParent;

        [ObservableProperty]
        private StorageContainer? newContainerLinkedStorageContainer;

        public bool HasBags => ContainerRows.Count > 0;

        public async Task LoadAsync(int packingListId)
        {
            PackingListId = packingListId;
            await RefreshAsync();
        }

        protected async Task RefreshAsync()
        {
            await SafeExecuteAsync(async () =>
            {
                var list = await PackingListService.GetPackingListByIdAsync(PackingListId);
                PackingListName = list.Name;

                var storageContainers = await containerService.GetContainerListAsync();
                AvailableStorageContainers = [.. storageContainers.OrderBy(container => container.Name, new NaturalStringComparer())];

                BuildContainerRows(list.Containers, list.Entries);
                BuildParentBagOptions(list.Containers);
                ShowEntries(list.Entries);
            }, UserMessages.Packing.FailedToLoadBags);
        }

        // Lets the Pack step show its entries from the same load as the bags.
        protected virtual void ShowEntries(IEnumerable<PackingListEntry> entries)
        {
        }

        protected IEnumerable<PackingContainerOption> BagOptions()
            => ParentBagOptions.Where(option => option.Container != null);

        private void BuildContainerRows(IEnumerable<PackingContainer> containers, IEnumerable<PackingListEntry> entries)
        {
            var rows = InTreeOrder(containers)
                .Select(container => new PackingContainerRow(
                    container,
                    MaterializedPath.DepthOf(container.Path),
                    entries.Where(entry => entry.PackingContainerId == container.Id).Select(entry => entry.DisplayName)))
                .ToList();

            ContainerRows.ReplaceAll(rows);
            OnPropertyChanged(nameof(HasBags));
        }

        private void BuildParentBagOptions(IEnumerable<PackingContainer> containers)
        {
            var options = new List<PackingContainerOption> { new(null, UserMessages.Packing.TopLevelBagOption) };
            options.AddRange(InTreeOrder(containers)
                .Select(container => new PackingContainerOption(container, PickerLabelFor(container))));

            ParentBagOptions = options;
        }

        private static IEnumerable<PackingContainer> InTreeOrder(IEnumerable<PackingContainer> containers)
            => containers.OrderBy(container => container.Path, MaterializedPath.TreeOrder);

        private static string PickerLabelFor(PackingContainer container)
        {
            var depth = MaterializedPath.DepthOf(container.Path);
            return depth == 0 ? container.DisplayName : $"{new string('-', depth)} {container.DisplayName}";
        }

        [RelayCommand]
        private async Task AddContainer()
        {
            if (string.IsNullOrWhiteSpace(NewContainerName)) return;

            await SafeExecuteAsync(async () =>
            {
                await PackingListService.AddPackingContainerAsync(
                    PackingListId,
                    NewContainerName.Trim(),
                    NewContainerParent?.Container?.Id,
                    NewContainerLinkedStorageContainer?.Id);

                NewContainerName = string.Empty;
                NewContainerParent = null;
                NewContainerLinkedStorageContainer = null;
            }, UserMessages.Packing.FailedToAddBag);

            await RefreshAsync();
        }

        [RelayCommand]
        private async Task RemoveContainer(PackingContainerRow row)
        {
            if (row == null) return;

            if (!await DialogService.ConfirmAsync(UserMessages.Packing.RemoveBagTitle, UserMessages.Packing.RemoveBagMessage(row.DisplayName))) return;

            await SafeExecuteAsync(async () =>
            {
                await PackingListService.RemovePackingContainerAsync(row.Container.Id);
            }, UserMessages.Packing.FailedToRemoveBag);

            await RefreshAsync();
        }
    }
}
