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
    // HANDOFF.md step 3 (Pack): the trip's bags as a tree. Entries go into bags by dragging,
    // by tapping one, or several at once in select mode, and are ticked as they go in; bags
    // nest by dragging one onto another. What that moves in inventory is decided by
    // PackingListService.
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
        private readonly HashSet<int> collapsedBagIds = [];
        private readonly HashSet<int> selectedEntryIds = [];
        private bool isLoosePileCollapsed;
        private PackingList? packingList;
        private PackingTreeRow? draggedRow;

        [ObservableProperty]
        private int packingListId;

        [ObservableProperty]
        private string packingListName = string.Empty;

        [ObservableProperty]
        private BulkObservableCollection<PackingTreeRow> rows = [];

        [ObservableProperty]
        private string packedSummary = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsFabVisible))]
        private bool isSelecting;

        [ObservableProperty]
        private string selectedCountText = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsFabVisible))]
        private bool isAddingBag;

        [ObservableProperty]
        private List<PackingContainerOption> parentBagOptions = [];

        [ObservableProperty]
        private List<StorageContainer> availableStorageContainers = [];

        [ObservableProperty]
        private string newBagName = string.Empty;

        [ObservableProperty]
        private PackingContainerOption? newBagParent;

        [ObservableProperty]
        private StorageContainer? newBagLinkedStorageContainer;

        public bool IsFabVisible => !IsSelecting && !IsAddingBag;

        public async Task LoadAsync(int packingListId)
        {
            PackingListId = packingListId;
            await RefreshAsync();
        }

        private async Task RefreshAsync()
        {
            await SafeExecuteAsync(async () =>
            {
                packingList = await packingListService.GetPackingListByIdAsync(PackingListId);
                PackingListName = packingList.Name;
                ShowTree();
            }, UserMessages.Packing.FailedToLoadBags);
        }

        private void ShowTree()
        {
            if (packingList == null) return;

            var viewState = new PackingTreeViewState(collapsedBagIds, isLoosePileCollapsed, selectedEntryIds);
            var tree = new PackingTree(packingList);
            Rows.ReplaceAll(tree.Rows(viewState));

            PackedSummary = UserMessages.Packing.PackedSummary(tree.PackedCount, tree.CountToPack);
            ShowSelection();
        }

        // =================================================================
        // THE TREE
        // =================================================================
        [RelayCommand]
        private void ToggleBagExpanded(PackingTreeBagRow row)
        {
            if (row.Container == null)
            {
                isLoosePileCollapsed = !isLoosePileCollapsed;
            }
            else if (row.IsExpanded)
            {
                collapsedBagIds.Add(row.Container.Id);
            }
            else
            {
                collapsedBagIds.Remove(row.Container.Id);
            }

            ShowTree();
        }

        [RelayCommand]
        private async Task TogglePacked(PackingTreeEntryRow row)
        {
            await SafeExecuteAsync(
                () => packingListService.SetEntryPackedAsync(row.Entry.Id, !row.IsPacked),
                UserMessages.Packing.FailedToMarkPacked);

            await RefreshAsync();
        }

        [RelayCommand]
        private async Task ToggleBagPacked(PackingTreeBagRow row)
        {
            if (row.Container == null || !row.CanBeTicked) return;

            await SafeExecuteAsync(
                () => packingListService.SetContainerPackedAsync(row.Container.Id, !row.IsPacked),
                UserMessages.Packing.FailedToTickBag);

            await RefreshAsync();
        }

        [RelayCommand]
        private async Task TapEntry(PackingTreeEntryRow row)
        {
            if (IsSelecting)
            {
                ToggleSelected(row);
                return;
            }

            var bag = await ChooseBagForPlacingAsync(UserMessages.Packing.PlaceEntryTitle(row.DisplayName));
            if (bag != null) await PlaceEntriesAsync([row.Entry], bag.Container?.Id);
        }

        [RelayCommand]
        private async Task ShowBagActions(PackingTreeBagRow row)
        {
            if (row.Container == null) return;

            var chosenAction = await DialogService.ChooseAsync(row.DisplayName, [
                UserMessages.Packing.PutInsideAnotherBagAction,
                UserMessages.Packing.AddBagInsideAction,
                UserMessages.Packing.RemoveBagAction]);

            switch (chosenAction)
            {
                case UserMessages.Packing.PutInsideAnotherBagAction:
                    await PutInsideChosenBagAsync(row.Container);
                    break;
                case UserMessages.Packing.AddBagInsideAction:
                    await ShowAddBagFormAsync(row.Container);
                    break;
                case UserMessages.Packing.RemoveBagAction:
                    await RemoveBagAsync(row.Container);
                    break;
            }
        }

        // =================================================================
        // DRAG AND DROP
        // =================================================================
        // A drag starts by holding a row. Holding an entry selects it, and dragging it on
        // takes the whole selection along.
        [RelayCommand]
        private void StartDrag(PackingTreeRow row)
        {
            draggedRow = row;

            if (row is PackingTreeEntryRow { IsSelected: false } heldEntryRow)
            {
                ToggleSelected(heldEntryRow);
            }
        }

        [RelayCommand]
        private void EndDrag() => draggedRow = null;

        [RelayCommand]
        private void DragOver(PackingTreeRow row) => row.IsDropTarget = true;

        [RelayCommand]
        private void DragLeave(PackingTreeRow row) => row.IsDropTarget = false;

        // Dropping onto an entry puts things in the bag that entry is in. Letting go over the
        // held row itself only leaves it selected.
        [RelayCommand]
        private async Task Drop(PackingTreeRow target)
        {
            target.IsDropTarget = false;
            var droppedRow = draggedRow;
            draggedRow = null;

            if (droppedRow == target) return;

            var targetBag = BagOf(target);
            switch (droppedRow)
            {
                case PackingTreeEntryRow:
                    await PlaceSelectionAsync(targetBag?.Id);
                    break;
                case PackingTreeBagRow { Container: not null } bagRow:
                    await MoveBagAsync(bagRow.Container, targetBag);
                    break;
            }
        }

        private PackingContainer? BagOf(PackingTreeRow row) => row switch
        {
            PackingTreeBagRow bagRow => bagRow.Container,
            PackingTreeEntryRow entryRow => packingList?.Containers.FirstOrDefault(bag => bag.Id == entryRow.Entry.PackingContainerId),
            _ => null
        };

        // =================================================================
        // SELECT MODE
        // =================================================================
        [RelayCommand]
        private void CancelSelecting()
        {
            EndSelecting();
            ShowTree();
        }

        // Back leaves select mode before it leaves the page.
        protected override async Task GoBack()
        {
            if (IsSelecting && !IsSettingsOpen)
            {
                CancelSelecting();
                return;
            }

            await base.GoBack();
        }

        private void ToggleSelected(PackingTreeEntryRow row)
        {
            row.IsSelected = !row.IsSelected;

            if (row.IsSelected)
            {
                selectedEntryIds.Add(row.Entry.Id);
            }
            else
            {
                selectedEntryIds.Remove(row.Entry.Id);
            }

            ShowSelection();
        }

        // Select mode lasts for as long as anything is selected.
        private void ShowSelection()
        {
            IsSelecting = selectedEntryIds.Count > 0;
            SelectedCountText = UserMessages.Packing.SelectedCount(selectedEntryIds.Count);
        }

        [RelayCommand]
        private async Task PlaceSelected()
        {
            if (!IsSelecting) return;

            var bag = await ChooseBagForPlacingAsync(UserMessages.Packing.PlaceSelectedTitle(selectedEntryIds.Count));
            if (bag != null) await PlaceSelectionAsync(bag.Container?.Id);
        }

        [RelayCommand]
        private async Task PackSelected()
        {
            if (!IsSelecting) return;

            var entriesToPack = SelectedEntries().Where(entry => entry.Status != PackingEntryStatus.Packed).ToList();
            EndSelecting();

            await SafeExecuteAsync(async () =>
            {
                foreach (var entry in entriesToPack)
                {
                    await packingListService.SetEntryPackedAsync(entry.Id, true);
                }
            }, UserMessages.Packing.FailedToMarkPacked);

            await RefreshAsync();
        }

        private async Task PlaceSelectionAsync(int? bagId)
        {
            var selectedEntries = SelectedEntries();
            EndSelecting();
            await PlaceEntriesAsync(selectedEntries, bagId);
        }

        private List<PackingListEntry> SelectedEntries()
            => packingList?.Entries.Where(entry => selectedEntryIds.Contains(entry.Id)).ToList() ?? [];

        private void EndSelecting()
        {
            selectedEntryIds.Clear();
            ShowSelection();
        }

        // =================================================================
        // PLACING ENTRIES AND MOVING BAGS
        // =================================================================
        private async Task<PackingContainerOption?> ChooseBagForPlacingAsync(string title)
        {
            if (packingList?.Containers.Count is null or 0)
            {
                await DialogService.ShowAlertAsync(UserMessages.Packing.NoBagsYetTitle, UserMessages.Packing.NoBagsYetMessage);
                return null;
            }

            return await ChooseOptionAsync(title, BagOptions(UserMessages.Packing.NotInABag));
        }

        private async Task PutInsideChosenBagAsync(PackingContainer bag)
        {
            var newParent = await ChooseOptionAsync(
                UserMessages.Packing.PutBagInsideTitle(bag.DisplayName),
                BagOptions(UserMessages.Packing.NotInsideAnotherBag, bag));

            if (newParent != null) await MoveBagAsync(bag, newParent.Container);
        }

        private async Task<PackingContainerOption?> ChooseOptionAsync(string title, List<PackingContainerOption> options)
        {
            var chosenLabel = await DialogService.ChooseAsync(title, options.Select(option => option.Label));
            return options.FirstOrDefault(option => option.Label == chosenLabel);
        }

        // Every bag in tree order, nested ones marked with dashes, then the choice of no bag.
        // A bag can't go inside itself, so excludedBag and the bags inside it are left out.
        private List<PackingContainerOption> BagOptions(string noBagLabel, PackingContainer? excludedBag = null)
        {
            var bags = packingList?.Containers ?? [];
            var options = bags
                .Where(bag => excludedBag == null || !MaterializedPath.IsInside(bag.Path, excludedBag.Path))
                .OrderBy(bag => bag.Path, MaterializedPath.TreeOrder)
                .Select(bag => new PackingContainerOption(bag, OptionLabelFor(bag)))
                .ToList();

            options.Add(new PackingContainerOption(null, noBagLabel));
            return options;
        }

        private static string OptionLabelFor(PackingContainer bag)
        {
            var depth = MaterializedPath.DepthOf(bag.Path);
            return depth == 0 ? bag.DisplayName : $"{new string('-', depth)} {bag.DisplayName}";
        }

        private async Task PlaceEntriesAsync(IEnumerable<PackingListEntry> entries, int? bagId)
        {
            var entriesToPlace = entries.Where(entry => entry.PackingContainerId != bagId).ToList();
            if (entriesToPlace.Count == 0) return;

            await SafeExecuteAsync(async () =>
            {
                foreach (var entry in entriesToPlace)
                {
                    await packingListService.PlaceEntryInContainerAsync(entry.Id, bagId);
                }
            }, UserMessages.Packing.FailedToPlaceEntry);

            await RefreshAsync();
        }

        // Dropping a bag onto itself, onto a bag inside it or where it already is does nothing.
        private async Task MoveBagAsync(PackingContainer bag, PackingContainer? newParent)
        {
            var isInsideItself = newParent != null && MaterializedPath.IsInside(newParent.Path, bag.Path);
            if (isInsideItself || newParent?.Id == bag.ParentPackingContainerId) return;

            await SafeExecuteAsync(
                () => packingListService.MovePackingContainerAsync(bag.Id, newParent?.Id),
                UserMessages.Packing.FailedToMoveBag);

            await RefreshAsync();
        }

        private async Task RemoveBagAsync(PackingContainer bag)
        {
            if (!await DialogService.ConfirmAsync(UserMessages.Packing.RemoveBagTitle, UserMessages.Packing.RemoveBagMessage(bag.DisplayName))) return;

            await SafeExecuteAsync(
                () => packingListService.RemovePackingContainerAsync(bag.Id),
                UserMessages.Packing.FailedToRemoveBag);

            await RefreshAsync();
        }

        // =================================================================
        // ADDING A BAG
        // =================================================================
        [RelayCommand]
        private Task ShowAddBag() => ShowAddBagFormAsync(null);

        private async Task ShowAddBagFormAsync(PackingContainer? parentBag)
        {
            await LoadStorageContainersOnceAsync();

            ParentBagOptions = BagOptions(UserMessages.Packing.NotInsideAnotherBag);
            NewBagParent = ParentBagOptions.First(option => option.Container?.Id == parentBag?.Id);
            IsAddingBag = true;
        }

        private async Task LoadStorageContainersOnceAsync()
        {
            if (AvailableStorageContainers.Count > 0) return;

            await SafeExecuteAsync(async () =>
            {
                var storageContainers = await containerService.GetContainerListAsync();
                AvailableStorageContainers = [.. storageContainers.OrderBy(container => container.Name, new NaturalStringComparer())];
            }, UserMessages.Packing.FailedToLoadBags);
        }

        // A bag linked to a storage container is named after it, unless it already has a name.
        partial void OnNewBagLinkedStorageContainerChanged(StorageContainer? value)
        {
            if (value != null && string.IsNullOrWhiteSpace(NewBagName)) NewBagName = value.Name;
        }

        [RelayCommand]
        private async Task AddBag()
        {
            if (string.IsNullOrWhiteSpace(NewBagName)) return;

            var isAdded = await SafeExecuteAsync(
                () => packingListService.AddPackingContainerAsync(PackingListId, NewBagName.Trim(), NewBagParent?.Container?.Id, NewBagLinkedStorageContainer?.Id),
                UserMessages.Packing.FailedToAddBag);

            if (isAdded) CloseAddBagForm();
            await RefreshAsync();
        }

        [RelayCommand]
        private void CloseAddBagForm()
        {
            IsAddingBag = false;
            NewBagName = string.Empty;
            NewBagParent = null;
            NewBagLinkedStorageContainer = null;
        }

        // =================================================================
        // NEXT STEP
        // =================================================================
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
