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
    // runs "return to home" for that item. Packing-only entries never appear here.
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
        private BulkObservableCollection<PackingGroup<PackingEntryRow>> groupedEntries = [];

        private List<PackingListEntry> entries = [];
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
                RebuildGroups();
            }, UserMessages.Packing.FailedToLoadEntriesToReturn);
        }

        private void RebuildGroups()
            => GroupedEntries.ReplaceAll(PackingEntryGroups.ByLocation(
                entries, locations, item => item.DefaultStorageLocationId,
                PackingEntryStatus.Returned, UserMessages.Packing.ReturnedGroupName));

        [RelayCommand]
        private async Task ReturnEntry(PackingEntryRow row)
        {
            if (row == null || row.IsComplete) return;

            await SafeExecuteAsync(async () =>
            {
                await packingListService.MarkEntryReturnedAsync(row.Entry.Id);
                row.Entry.Status = PackingEntryStatus.Returned;
                RebuildGroups();
            }, UserMessages.Packing.FailedToMarkReturned);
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
