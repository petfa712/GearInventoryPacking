using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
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
    // HANDOFF.md step 1 (Select): search by name/description/tags, filter by tag and
    // location. Selection state is kept on each SelectableItemRow, separate from the
    // filtered/visible list, so it survives search changes.
    public partial class PackingSelectViewModel(
        IPackingListService packingListService,
        IItemService itemService,
        IStorageLocationService locationService,
        ILogger<PackingSelectViewModel> logger,
        IDialogService dialogService,
        INavigationService navigationService,
        INotificationService notificationService,
        IMainThreadDispatcher dispatcher)
        : AppViewModel(logger, dialogService, navigationService, notificationService, dispatcher)
    {
        private readonly List<SelectableItemRow> allItemRows = [];
        private bool isTemplate;

        [ObservableProperty]
        private int packingListId;

        [ObservableProperty]
        private string packingListName = string.Empty;

        [ObservableProperty]
        private string searchText = string.Empty;

        [ObservableProperty]
        private StorageLocation? locationFilter;

        [ObservableProperty]
        private BulkObservableCollection<SelectableItemRow> filteredItemRows = [];

        [ObservableProperty]
        private BulkObservableCollection<PackingOnlyRow> packingOnlyEntries = [];

        [ObservableProperty]
        private List<StorageLocation> availableLocations = [];

        public TagFilterViewModel TagFilter { get; } = new();

        [ObservableProperty]
        private string newPackingOnlyName = string.Empty;

        [ObservableProperty]
        private bool showSelectedOnly;

        public int SelectedCount => allItemRows.Count(row => row.IsSelected) + PackingOnlyEntries.Count;
        public bool HasSelection => SelectedCount > 0;

        // Hidden while searching or filtering, so matching gear starts at the top.
        public bool IsPackingOnlySectionVisible => !IsSearchingOrFiltering;

        private bool IsSearchingOrFiltering =>
            !string.IsNullOrWhiteSpace(SearchText) || TagFilter.SelectedTag != null || LocationFilter != null;

        public async Task LoadAsync(int packingListId)
        {
            PackingListId = packingListId;

            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.GetPackingListByIdAsync(packingListId);
                PackingListName = list.Name;
                isTemplate = list.Status == PackingListStatus.Template;

                var items = await itemService.GetAllItemsAsync();
                var tags = await itemService.GetAllTagsAsync();
                var locations = await locationService.GetLocationListAsync();
                AvailableLocations = [.. locations.OrderBy(location => location.Name, new NaturalStringComparer())];

                var selectedItemIds = list.Entries
                    .Where(entry => entry.InventoryItemId.HasValue)
                    .Select(entry => entry.InventoryItemId!.Value)
                    .ToHashSet();

                allItemRows.Clear();
                allItemRows.AddRange(items
                    .OrderBy(item => item.Name, new NaturalStringComparer())
                    .Select(item => new SelectableItemRow(item) { IsSelected = selectedItemIds.Contains(item.Id) }));

                TagFilter.Initialize(TagsOnAnyItem(tags), onSelectedTagChanged: ApplyFilter);

                PackingOnlyEntries.ReplaceAll(list.Entries
                    .Where(entry => !entry.InventoryItemId.HasValue)
                    .Select(entry => new PackingOnlyRow(entry.DisplayName, entry.Quantity)));

                ApplyFilter();
                NotifySelectionChanged();
            }, UserMessages.Packing.FailedToLoadItemsToSelect);
        }

        // Only items are selectable here, so a tag used only on containers would always
        // filter down to nothing.
        private IEnumerable<TagDTO> TagsOnAnyItem(IEnumerable<TagDTO> tags)
        {
            var tagNamesOnItems = allItemRows.SelectMany(row => row.TagNames).ToHashSet();
            return tags.Where(tag => tagNamesOnItems.Contains(tag.Name));
        }

        partial void OnSearchTextChanged(string value) => ApplyFilter();
        partial void OnLocationFilterChanged(StorageLocation? value) => ApplyFilter();
        partial void OnShowSelectedOnlyChanged(bool value) => ApplyFilter();

        private void ApplyFilter()
        {
            var term = SearchText?.Trim() ?? string.Empty;
            var tag = TagFilter.SelectedTag;

            var matches = allItemRows.Where(row =>
                (string.IsNullOrEmpty(term) || row.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
                && (tag == null || row.TagNames.Contains(tag.Name))
                && (LocationFilter == null || row.LocationName == LocationFilter.Name)
                && (!ShowSelectedOnly || row.IsSelected));

            FilteredItemRows.ReplaceAll(matches);
            OnPropertyChanged(nameof(IsPackingOnlySectionVisible));
        }

        private void NotifySelectionChanged()
        {
            OnPropertyChanged(nameof(SelectedCount));
            OnPropertyChanged(nameof(HasSelection));
        }

        [RelayCommand]
        private void ToggleSelection(SelectableItemRow row)
        {
            if (row == null) return;
            row.IsSelected = !row.IsSelected;
            NotifySelectionChanged();

            if (ShowSelectedOnly) ApplyFilter();
        }

        [RelayCommand]
        private async Task ClearSelection()
        {
            if (!await DialogService.ConfirmAsync(UserMessages.Packing.ClearSelectionTitle, UserMessages.Packing.ClearSelectionMessage(SelectedCount))) return;

            foreach (var row in allItemRows)
            {
                row.IsSelected = false;
            }
            PackingOnlyEntries.Clear();
            ShowSelectedOnly = false;

            NotifySelectionChanged();
            ApplyFilter();
        }

        [RelayCommand]
        private void ClearFilters()
        {
            TagFilter.Clear();
            LocationFilter = null;
            SearchText = string.Empty;
        }

        [RelayCommand]
        private void AddPackingOnlyEntry()
        {
            if (string.IsNullOrWhiteSpace(NewPackingOnlyName)) return;

            PackingOnlyEntries.Add(new PackingOnlyRow(NewPackingOnlyName.Trim(), 1));
            NewPackingOnlyName = string.Empty;
            NotifySelectionChanged();
        }

        [RelayCommand]
        private void IncreaseQuantity(PackingOnlyRow row) => row.Quantity++;

        [RelayCommand]
        private void DecreaseQuantity(PackingOnlyRow row)
        {
            if (row.Quantity > 1) row.Quantity--;
        }

        [RelayCommand]
        private void RemovePackingOnlyEntry(PackingOnlyRow row)
        {
            if (row == null) return;
            PackingOnlyEntries.Remove(row);
            NotifySelectionChanged();
        }

        [RelayCommand]
        private async Task Save()
        {
            var success = await SafeExecuteAsync(async () =>
            {
                var selections = allItemRows
                    .Where(row => row.IsSelected)
                    .Select(row => new PackingEntrySelectionDTO { DisplayName = row.Name, Quantity = 1, InventoryItemId = row.Item.Id })
                    .Concat(PackingOnlyEntries.Select(row =>
                        new PackingEntrySelectionDTO { DisplayName = row.DisplayName, Quantity = row.Quantity, InventoryItemId = null }));

                await packingListService.ReplaceEntriesAsync(PackingListId, selections);
            }, UserMessages.Packing.FailedToSaveSelection);

            if (success)
            {
                await NotificationService.ShowSnackbarAsync(UserMessages.Packing.SelectionSaved(SelectedCount, PackingListName));
                await GoToNextStepAsync();
            }
        }

        // A trip moves on to step 2 (Gather); a template has no further steps.
        private Task GoToNextStepAsync()
            => isTemplate
                ? NavigationService.GoToPackingListAsync()
                : NavigationService.GoToPackingGatherAsync(PackingListId);
    }
}
