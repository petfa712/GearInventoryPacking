using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Enums;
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
    // HANDOFF.md step 3 (Pack): organize entries into nestable PackingContainers.
    // Packing into a container linked to real inventory moves the item there; the
    // packing-only-bag-resolves-upward rule itself lives in PackingListService, not
    // here - this view model only has to pass the chosen container's id along.
    public partial class PackingPackViewModel(
        IPackingListService packingListService,
        IStorageContainerService containerService,
        ILogger<PackingPackViewModel> logger,
        IDialogService dialogService,
        INavigationService navigationService,
        INotificationService notificationService,
        IMainThreadDispatcher dispatcher)
        : AppViewModel(logger, dialogService, navigationService, notificationService, dispatcher)
    {
        [ObservableProperty]
        private int packingListId;

        [ObservableProperty]
        private string packingListName = string.Empty;

        [ObservableProperty]
        private BulkObservableCollection<UnpackedEntryRow> unpackedEntries = [];

        [ObservableProperty]
        private BulkObservableCollection<PackingContainerRow> containerRows = [];

        [ObservableProperty]
        private List<PackingContainerOption> containerOptions = [];

        [ObservableProperty]
        private List<StorageContainer> availableStorageContainers = [];

        [ObservableProperty]
        private string newContainerName = string.Empty;

        [ObservableProperty]
        private PackingContainerOption? newContainerParent;

        [ObservableProperty]
        private StorageContainer? newContainerLinkedStorageContainer;

        public bool HasEntriesToPack => UnpackedEntries.Count > 0;
        public bool HasBags => ContainerRows.Count > 0;

        public async Task LoadAsync(int packingListId)
        {
            PackingListId = packingListId;
            await RefreshAsync();
        }

        private async Task RefreshAsync()
        {
            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.GetPackingListByIdAsync(PackingListId);
                PackingListName = list.Name;

                AvailableStorageContainers = await containerService.GetContainerListAsync();

                BuildContainerRows(list.Containers, list.Entries);
                BuildContainerOptions(list.Containers);

                UnpackedEntries.ReplaceAll(list.Entries
                    .Where(entry => entry.Status != PackingEntryStatus.Packed && entry.Status != PackingEntryStatus.Returned)
                    .Select(entry => new UnpackedEntryRow(entry)));
                OnPropertyChanged(nameof(HasEntriesToPack));
            }, UserMessages.Packing.FailedToLoadBags);
        }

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

        private void BuildContainerOptions(IEnumerable<PackingContainer> containers)
        {
            var options = new List<PackingContainerOption> { new(null, UserMessages.Packing.TopLevelBagOption) };
            options.AddRange(InTreeOrder(containers)
                .Select(container => new PackingContainerOption(container, PickerLabelFor(container))));

            ContainerOptions = options;
        }

        private static IEnumerable<PackingContainer> InTreeOrder(IEnumerable<PackingContainer> containers)
            => containers.OrderBy(container => container.Path, MaterializedPath.TreeOrder);

        private static string PickerLabelFor(PackingContainer container)
        {
            var depth = MaterializedPath.DepthOf(container.Path);
            return depth == 0 ? container.DisplayName : $"{new string('-', depth)} {container.DisplayName}";
        }

        [RelayCommand]
        private async Task PackEntry(UnpackedEntryRow row)
        {
            if (row?.SelectedContainer?.Container == null) return;

            await SafeExecuteAsync(async () =>
            {
                await packingListService.PackEntryIntoContainerAsync(row.Entry.Id, row.SelectedContainer.Container.Id);
            }, UserMessages.Packing.FailedToPackEntry);

            await RefreshAsync();
        }

        [RelayCommand]
        private async Task AddContainer()
        {
            if (string.IsNullOrWhiteSpace(NewContainerName)) return;

            await SafeExecuteAsync(async () =>
            {
                await packingListService.AddPackingContainerAsync(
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
                await packingListService.RemovePackingContainerAsync(row.Container.Id);
            }, UserMessages.Packing.FailedToRemoveBag);

            await RefreshAsync();
        }

        [RelayCommand]
        private async Task StartReturning()
        {
            await SafeExecuteAsync(async () =>
            {
                await packingListService.AdvanceStatusAsync(PackingListId, PackingListStatus.Returning);
                await NavigationService.GoToPackingReturnAsync(PackingListId);
            }, UserMessages.Packing.FailedToStartReturning);
        }
    }
}
