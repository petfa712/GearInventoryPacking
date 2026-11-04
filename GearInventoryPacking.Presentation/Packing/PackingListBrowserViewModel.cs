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
                EmptyStateMessage = UserMessages.Packing.NoPackingListsYet;
                SetData(lists, list => list.CreatedAt, Comparer<DateTime>.Create((a, b) => b.CompareTo(a)));
            }, UserMessages.Packing.FailedToLoadPackingLists);
        }

        protected override bool FilterCriterion(PackingList packingList, string searchTerm)
            => packingList.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase);

        [RelayCommand]
        private async Task CreateTrip()
        {
            var name = await DialogService.PromptForTextAsync(
                UserMessages.Packing.NewTripTitle, UserMessages.Packing.NewTripPrompt, placeholder: UserMessages.Packing.NewTripPlaceholder);
            if (string.IsNullOrWhiteSpace(name)) return;

            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.CreatePackingListAsync(name, PackingListStatus.Draft);
                await NavigationService.GoToPackingSelectAsync(list.Id);
            }, UserMessages.Packing.FailedToCreateTrip);
        }

        [RelayCommand]
        private async Task CreateTemplate()
        {
            var name = await DialogService.PromptForTextAsync(
                UserMessages.Packing.NewTemplateTitle, UserMessages.Packing.NewTemplatePrompt, placeholder: UserMessages.Packing.NewTemplatePlaceholder);
            if (string.IsNullOrWhiteSpace(name)) return;

            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.CreatePackingListAsync(name, PackingListStatus.Template);
                await NavigationService.GoToPackingSelectAsync(list.Id);
            }, UserMessages.Packing.FailedToCreateTemplate);
        }

        [RelayCommand]
        private async Task CreateFromTemplate(PackingList template)
        {
            if (template == null) return;

            var name = await DialogService.PromptForTextAsync(
                UserMessages.Packing.NewTripTitle, UserMessages.Packing.NewTripFromTemplatePrompt(template.Name), placeholder: template.Name);
            if (string.IsNullOrWhiteSpace(name)) return;

            await SafeExecuteAsync(async () =>
            {
                var list = await packingListService.CreatePackingListFromTemplateAsync(template.Id, name);
                await NavigationService.GoToPackingSelectAsync(list.Id);
            }, UserMessages.Packing.FailedToCreateTripFromTemplate);
        }

        [RelayCommand]
        private async Task DeleteList(PackingList list)
        {
            if (list == null) return;

            await DeleteEntityAsync(
                list.Name,
                list.Id,
                UserMessages.Packing.PackingListTypeName,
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
