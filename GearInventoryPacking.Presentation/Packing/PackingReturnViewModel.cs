using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Enums;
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

        public async Task LoadAsync(int packingListId)
        {
            PackingListId = packingListId;

            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.GetPackingListByIdAsync(packingListId);
                PackingListName = list.Name;

                var locations = await locationService.GetLocationListAsync();

                GroupedEntries.ReplaceAll(PackingEntryGroups.ByLocation(
                    list.Entries, locations, item => item.DefaultStorageLocationId, PackingEntryStatus.Returned));
            }, UserMessages.Packing.FailedToLoadEntriesToReturn);
        }

        [RelayCommand]
        private async Task ReturnEntry(PackingEntryRow row)
        {
            if (row == null || row.IsComplete) return;

            await SafeExecuteAsync(async () =>
            {
                await packingListService.MarkEntryReturnedAsync(row.Entry.Id);
                row.IsComplete = true;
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
