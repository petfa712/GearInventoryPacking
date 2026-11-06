using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Interfaces.Services;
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
        : BasePackingBagsViewModel(packingListService, containerService, logger, dialogService, navigationService, notificationService, dispatcher)
    {
        private bool hasChosenStartingTab;

        [ObservableProperty]
        private BulkObservableCollection<PackingListEntry> unpackedEntries = [];

        [ObservableProperty]
        private bool isBagsTabSelected;

        public bool HasEntriesToPack => UnpackedEntries.Count > 0;
        public string ToPackTabText => UserMessages.Packing.ToPackTab(UnpackedEntries.Count);
        public string BagsTabText => UserMessages.Packing.BagsTab(ContainerRows.Count);

        protected override void ShowEntries(IEnumerable<PackingListEntry> entries)
        {
            UnpackedEntries.ReplaceAll(entries
                .Where(entry => entry.Status != PackingEntryStatus.Packed && entry.Status != PackingEntryStatus.Returned));

            OnPropertyChanged(nameof(HasEntriesToPack));
            OnPropertyChanged(nameof(ToPackTabText));
            OnPropertyChanged(nameof(BagsTabText));
            OpenOnBagsTabWhenThereAreNoBags();
        }

        private void OpenOnBagsTabWhenThereAreNoBags()
        {
            if (hasChosenStartingTab) return;

            IsBagsTabSelected = !HasBags;
            hasChosenStartingTab = true;
        }

        [RelayCommand]
        private async Task PackEntry(PackingListEntry entry)
        {
            if (entry == null) return;

            var bag = await ChooseBagForAsync(entry);
            if (bag?.Container == null) return;

            await SafeExecuteAsync(async () =>
            {
                await PackingListService.PackEntryIntoContainerAsync(entry.Id, bag.Container.Id);
            }, UserMessages.Packing.FailedToPackEntry);

            await RefreshAsync();
        }

        private async Task<PackingContainerOption?> ChooseBagForAsync(PackingListEntry entry)
        {
            var bags = BagOptions().ToList();
            if (bags.Count == 0)
            {
                await DialogService.ShowAlertAsync(UserMessages.Packing.NoBagsYetTitle, UserMessages.Packing.NoBagsYetMessage);
                IsBagsTabSelected = true;
                return null;
            }

            var chosenLabel = await DialogService.ChooseAsync(
                UserMessages.Packing.ChooseBagTitle(entry.DisplayName),
                bags.Select(bag => bag.Label));

            return bags.FirstOrDefault(bag => bag.Label == chosenLabel);
        }

        [RelayCommand]
        private async Task StartReturning()
        {
            await SafeExecuteAsync(async () =>
            {
                await PackingListService.AdvanceStatusAsync(PackingListId, PackingListStatus.Returning);
                await NavigationService.GoToPackingReturnAsync(PackingListId);
            }, UserMessages.Packing.FailedToStartReturning);
        }
    }
}
