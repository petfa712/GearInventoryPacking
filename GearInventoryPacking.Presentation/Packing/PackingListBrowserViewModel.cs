using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.BaseViewModels;
using GearInventoryPacking.Presentation.Components;
using GearInventoryPacking.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Presentation.Packing
{
    public partial class PackingListBrowserViewModel(
        IPackingListService packingListService,
        ILogger<PackingListBrowserViewModel> logger,
        IDialogService dialogService,
        INavigationService navigationService,
        INotificationService notificationService,
        IMainThreadDispatcher dispatcher)
        : BaseListViewModel<PackingList>(logger, dialogService, navigationService, notificationService, dispatcher)
    {
        [ObservableProperty]
        private BulkObservableCollection<PackingList> filteredPackingLists = [];
        protected override BulkObservableCollection<PackingList> FilteredItemsTarget
        {
            get => FilteredPackingLists;
            set => FilteredPackingLists = value;
        }

        private readonly List<PackingList> allPackingLists = [];
        protected override List<PackingList> AllItemsTarget => allPackingLists;

        public override async Task OnAppearingAsync()
        {
            await base.OnAppearingAsync();
            await LoadPackingListsCommand.ExecuteAsync(null);
        }

        [RelayCommand]
        public async Task LoadPackingLists()
        {
            await SafeExecuteAsync(async () =>
            {
                var lists = await packingListService.GetAllPackingListsAsync();
                EmptyStateMessage = "No packing lists yet - create a trip or a template to get started.";
                SetData(lists, list => list.CreatedAt, Comparer<DateTime>.Create((a, b) => b.CompareTo(a)));
            }, "Failed to load packing lists.");
        }

        protected override bool FilterCriterion(PackingList packingList, string searchTerm)
            => packingList.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase);

        [RelayCommand]
        private async Task CreateTrip()
        {
            var name = await DialogService.PromptForTextAsync("New trip", "Name this trip", placeholder: "Weekend camping");
            if (string.IsNullOrWhiteSpace(name)) return;

            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.CreatePackingListAsync(name, PackingListStatus.Draft);
                await NavigationService.GoToPackingSelectAsync(list.Id);
            }, "Failed to create trip.");
        }

        [RelayCommand]
        private async Task CreateTemplate()
        {
            var name = await DialogService.PromptForTextAsync("New template", "Name this template", placeholder: "Camping gear");
            if (string.IsNullOrWhiteSpace(name)) return;

            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.CreatePackingListAsync(name, PackingListStatus.Template);
                await NavigationService.GoToPackingSelectAsync(list.Id);
            }, "Failed to create template.");
        }

        [RelayCommand]
        private async Task CreateFromTemplate(PackingList template)
        {
            if (template == null) return;

            var name = await DialogService.PromptForTextAsync("New trip", $"Name this trip (from \"{template.Name}\")", placeholder: template.Name);
            if (string.IsNullOrWhiteSpace(name)) return;

            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.CreatePackingListFromTemplateAsync(template.Id, name);
                await NavigationService.GoToPackingSelectAsync(list.Id);
            }, "Failed to create trip from template.");
        }

        [RelayCommand]
        private async Task DeleteList(PackingList list)
        {
            if (list == null) return;

            await DeleteEntityAsync(
                list.Name,
                list.Id,
                "packing list",
                hasContentCheck: null,
                deleteAction: id => packingListService.DeletePackingListAsync(id),
                onSuccess: () =>
                {
                    allPackingLists.Remove(list);
                    ApplyFilter();
                });
        }

        // Tapping continues wherever the list currently is - a template instead offers
        // to start a new trip from it, since a template is never "gathered" itself.
        [RelayCommand]
        private async Task OpenList(PackingList list)
        {
            if (list == null) return;

            if (list.Status == PackingListStatus.Template)
            {
                await CreateFromTemplate(list);
                return;
            }

            await (list.Status switch
            {
                PackingListStatus.Gathering => NavigationService.GoToPackingGatherAsync(list.Id),
                PackingListStatus.Packing => NavigationService.GoToPackingPackAsync(list.Id),
                PackingListStatus.Returning => NavigationService.GoToPackingReturnAsync(list.Id),
                _ => NavigationService.GoToPackingSelectAsync(list.Id),
            });
        }

        // Swiping always goes to Select, regardless of status, so the owner can adjust
        // a list's (or template's) own entries at any point.
        [RelayCommand]
        private async Task EditSelection(PackingList list)
        {
            if (list == null) return;
            await NavigationService.GoToPackingSelectAsync(list.Id);
        }
    }
}
