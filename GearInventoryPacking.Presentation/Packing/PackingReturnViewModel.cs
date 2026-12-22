using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using GearInventoryPacking.Presentation.Components;
using GearInventoryPacking.Presentation.Helpers;
using GearInventoryPacking.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Presentation.Packing
{
    // HANDOFF.md step 4 (Return): grouped by where each thing lives, down to its container.
    // Checking off runs "return to home" for that item, or for the storage container of a
    // bag that was ticked into another bag. Packing-only entries never appear here.
    public partial class PackingReturnViewModel(
        IPackingListService packingListService,
        IStorageLocationService locationService,
        IMaterializedPathsService pathsService,
        ILogger<PackingReturnViewModel> logger,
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
        private BulkObservableCollection<PackingGroup<PackingChecklistRow>> groupedEntries = [];

        private List<PackingListEntry> entries = [];
        private List<PackingContainer> bags = [];
        private InventoryPlaceNames? placeNames;

        public async Task LoadAsync(int packingListId)
        {
            PackingListId = packingListId;

            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.GetPackingListByIdAsync(packingListId);
                PackingListName = list.Name;

                var locations = await locationService.GetLocationListAsync();
                placeNames = await InventoryPlaceNames.ForListAsync(pathsService, locations, list);
                entries = list.Entries.ToList();
                bags = list.Containers.ToList();
                RebuildGroups();
            }, UserMessages.Packing.FailedToLoadEntriesToReturn);
        }

        private void RebuildGroups()
        {
            if (placeNames == null) return;

            var entryRows = entries
                .Where(entry => entry.InventoryItemId.HasValue)
                .Select(entry => new PackingEntryRow(entry, placeNames.HomePlaceOf(entry.InventoryItem), entry.Status == PackingEntryStatus.Returned));
            var bagRows = bags
                .Where(HasMovedStorageContainer)
                .Select(bag => new PackingChecklistBagRow(bag, placeNames.HomePlaceOf(bag.StorageContainer), bag.Status == PackingEntryStatus.Returned));

            GroupedEntries.ReplaceAll(PackingChecklistGroups.ByPlace(
                entryRows.Concat<PackingChecklistRow>(bagRows), UserMessages.Packing.ReturnedGroupName));
        }

        private static bool HasMovedStorageContainer(PackingContainer bag)
            => bag.StorageContainerId.HasValue
                && bag.ParentPackingContainerId.HasValue
                && bag.Status is PackingEntryStatus.Packed or PackingEntryStatus.Returned;

        [RelayCommand]
        private async Task MarkReturned(PackingChecklistRow row)
        {
            if (row == null || row.IsComplete) return;

            await SafeExecuteAsync(async () =>
            {
                await ReturnHomeAsync(row);
                RebuildGroups();
            }, UserMessages.Packing.FailedToMarkReturned);
        }

        private async Task ReturnHomeAsync(PackingChecklistRow row)
        {
            switch (row)
            {
                case PackingEntryRow entryRow:
                    await packingListService.MarkEntryReturnedAsync(entryRow.Entry.Id);
                    entryRow.Entry.Status = PackingEntryStatus.Returned;
                    break;
                case PackingChecklistBagRow bagRow:
                    await packingListService.MarkContainerReturnedAsync(bagRow.Bag.Id);
                    bagRow.Bag.Status = PackingEntryStatus.Returned;
                    break;
            }
        }

        [RelayCommand]
        private async Task CompleteTrip()
        {
            await SafeExecuteAsync(async () =>
            {
                await packingListService.AdvanceStatusAsync(PackingListId, PackingListStatus.Completed);
                await NavigationService.GoToPackingListAsync();
            }, UserMessages.Packing.FailedToCompleteTrip);
        }
    }
}
