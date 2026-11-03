using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using GearInventoryPacking.Presentation.Components;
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
                var locationNamesById = locations.ToDictionary(location => location.Id, location => location.Name);

                var groups = list.Entries
                    .Where(entry => entry.InventoryItemId.HasValue)
                    .GroupBy(entry => ResolveLocationName(entry.InventoryItem?.DefaultStorageLocationId, locationNamesById))
                    .OrderBy(group => group.Key)
                    .Select(group => new PackingGroup<PackingEntryRow>(
                        group.Key,
                        group.Select(entry => new PackingEntryRow(entry) { IsComplete = entry.Status == PackingEntryStatus.Returned })))
                    .ToList();

                GroupedEntries.ReplaceAll(groups);
            }, "Failed to load entries to return.");
        }

        private static string ResolveLocationName(int? locationId, Dictionary<int, string> locationNamesById)
            => locationId.HasValue && locationNamesById.TryGetValue(locationId.Value, out var name) ? name : "Unplaced";

        [RelayCommand]
        private async Task ReturnEntry(PackingEntryRow row)
        {
            if (row == null || row.IsComplete) return;

            await SafeExecuteAsync(async () =>
            {
                await packingListService.MarkEntryReturnedAsync(row.Entry.Id);
                row.IsComplete = true;
            }, "Failed to mark the entry returned.");
        }

        [RelayCommand]
        private async Task CompleteTrip()
        {
            await SafeExecuteAsync(async () =>
            {
                await packingListService.AdvanceStatusAsync(PackingListId, PackingListStatus.Completed);
                await NavigationService.GoToPackingListAsync();
            }, "Failed to complete the trip.");
        }
    }
}
