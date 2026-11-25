using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using GearInventoryPacking.Presentation.Components;
using GearInventoryPacking.Presentation.Helpers;
using GearInventoryPacking.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Presentation.Packing
{
    // HANDOFF.md step 4 (Return): grouped by default (home) location. Checking off
    // runs "return to home" for that item, or for the storage container of a bag that was
    // ticked into another bag. Packing-only entries never appear here.
    public partial class PackingReturnViewModel(
        IPackingListService packingListService,
        IStorageLocationService locationService,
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
        private List<StorageLocation> locations = [];

        public async Task LoadAsync(int packingListId)
        {
            PackingListId = packingListId;

            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.GetPackingListByIdAsync(packingListId);
                PackingListName = list.Name;

                locations = await locationService.GetLocationListAsync();
                entries = list.Entries.ToList();
                bags = list.Containers.ToList();
                RebuildGroups();
            }, UserMessages.Packing.FailedToLoadEntriesToReturn);
        }

        private void RebuildGroups()
        {
            var entryRows = entries
                .Where(entry => entry.InventoryItemId.HasValue)
                .Select(entry => new PackingEntryRow(entry, entry.Status == PackingEntryStatus.Returned));
            var bagRows = bags
                .Where(HasMovedStorageContainer)
                .Select(bag => new PackingChecklistBagRow(bag, bag.Status == PackingEntryStatus.Returned));

            GroupedEntries.ReplaceAll(PackingChecklistGroups.ByLocation(
                entryRows.Concat<PackingChecklistRow>(bagRows), locations, row => row.HomeLocationId, UserMessages.Packing.ReturnedGroupName));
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
