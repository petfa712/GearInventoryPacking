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
    // HANDOFF.md step 2 (Gather): grouped by where each item is now, down to its container.
    // The list has a packing spot location chosen when gathering starts; checking an entry
    // off moves its item there. Packing-only entries never appear here.
    public partial class PackingGatherViewModel(
        IPackingListService packingListService,
        IStorageLocationService locationService,
        IMaterializedPathsService pathsService,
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
        private BulkObservableCollection<PackingGroup<PackingChecklistRow>> groupedEntries = [];

        private List<PackingListEntry> entries = [];
        private InventoryPlaceNames? placeNames;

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
                placeNames = await InventoryPlaceNames.ForListAsync(pathsService, AvailableLocations, list);

                entries = list.Entries.ToList();
                RebuildGroups();
            }, UserMessages.Packing.FailedToLoadEntriesToGather);
        }

        private void RebuildGroups()
        {
            if (placeNames == null) return;

            var rows = entries
                .Where(entry => entry.InventoryItemId.HasValue)
                .Select(entry => new PackingEntryRow(entry, placeNames.CurrentPlaceOf(entry.InventoryItem), entry.Status == PackingEntryStatus.Gathered));

            GroupedEntries.ReplaceAll(PackingChecklistGroups.ByPlace(rows, UserMessages.Packing.GatheredGroupName));
        }

        [RelayCommand]
        private async Task BeginGathering()
        {
            if (SelectedPackingSpot == null) return;

            await SafeExecuteAsync(async () =>
            {
                await packingListService.BeginGatheringAsync(PackingListId, SelectedPackingSpot.Id);
                HasPackingSpot = true;
            }, UserMessages.Packing.FailedToStartGathering);
        }

        [RelayCommand]
        private async Task GatherEntry(PackingEntryRow row)
        {
            if (row == null || row.IsComplete) return;

            await SafeExecuteAsync(async () =>
            {
                await packingListService.MarkEntryGatheredAsync(row.Entry.Id);
                row.Entry.Status = PackingEntryStatus.Gathered;
                RebuildGroups();
            }, UserMessages.Packing.FailedToMarkGathered);
        }

        [RelayCommand]
        private async Task StartPacking()
        {
            await SafeExecuteAsync(async () =>
            {
                await packingListService.AdvanceStatusAsync(PackingListId, PackingListStatus.Packing);
                await NavigationService.GoToPackingPackAsync(PackingListId);
            }, UserMessages.Packing.FailedToStartPacking);
        }
    }
}
