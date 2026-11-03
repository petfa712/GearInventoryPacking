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
    // HANDOFF.md step 2 (Gather): grouped by current inventory location. The list has
    // a packing spot location chosen when gathering starts; checking an entry off
    // moves its item there. Packing-only entries never appear here.
    public partial class PackingGatherViewModel(
        IPackingListService packingListService,
        IStorageLocationService locationService,
        ILogger<PackingGatherViewModel> logger,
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
        private bool hasPackingSpot;

        [ObservableProperty]
        private StorageLocation? selectedPackingSpot;

        [ObservableProperty]
        private List<StorageLocation> availableLocations = [];

        [ObservableProperty]
        private BulkObservableCollection<PackingGroup<PackingEntryRow>> groupedEntries = [];

        public async Task LoadAsync(int packingListId)
        {
            PackingListId = packingListId;

            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.GetPackingListByIdAsync(packingListId);
                PackingListName = list.Name;
                HasPackingSpot = list.PackingSpotLocationId.HasValue;

                AvailableLocations = await locationService.GetLocationListAsync();
                SelectedPackingSpot = AvailableLocations.FirstOrDefault(location => location.Id == list.PackingSpotLocationId);

                BuildGroups(list.Entries);
            }, "Failed to load entries to gather.");
        }

        private void BuildGroups(IEnumerable<PackingListEntry> entries)
        {
            var locationNamesById = AvailableLocations.ToDictionary(location => location.Id, location => location.Name);

            var groups = entries
                .Where(entry => entry.InventoryItemId.HasValue)
                .GroupBy(entry => ResolveLocationName(entry.InventoryItem?.CurrentStorageLocationId, locationNamesById))
                .OrderBy(group => group.Key)
                .Select(group => new PackingGroup<PackingEntryRow>(
                    group.Key,
                    group.Select(entry => new PackingEntryRow(entry) { IsComplete = entry.Status == PackingEntryStatus.Gathered })))
                .ToList();

            GroupedEntries.ReplaceAll(groups);
        }

        private static string ResolveLocationName(int? locationId, Dictionary<int, string> locationNamesById)
            => locationId.HasValue && locationNamesById.TryGetValue(locationId.Value, out var name) ? name : "Unplaced";

        [RelayCommand]
        private async Task BeginGathering()
        {
            if (SelectedPackingSpot == null) return;

            await SafeExecuteAsync(async () =>
            {
                await packingListService.BeginGatheringAsync(PackingListId, SelectedPackingSpot.Id);
                HasPackingSpot = true;
            }, "Failed to start gathering.");
        }

        [RelayCommand]
        private async Task GatherEntry(PackingEntryRow row)
        {
            if (row == null || row.IsComplete) return;

            await SafeExecuteAsync(async () =>
            {
                await packingListService.MarkEntryGatheredAsync(row.Entry.Id);
                row.IsComplete = true;
            }, "Failed to mark the entry gathered.");
        }

        [RelayCommand]
        private async Task StartPacking()
        {
            await SafeExecuteAsync(async () =>
            {
                await packingListService.AdvanceStatusAsync(PackingListId, PackingListStatus.Packing);
                await NavigationService.GoToPackingPackAsync(PackingListId);
            }, "Failed to advance to packing.");
        }
    }
}
