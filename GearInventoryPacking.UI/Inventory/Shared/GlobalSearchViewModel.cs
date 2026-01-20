using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.BaseViewModels;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Inventory.Shared
{
    public partial class GlobalSearchViewModel : BaseListViewModel<StorageContentDTO>
    {
        private readonly ISharedInventoryService inventoryService;

        [ObservableProperty]
        private ObservableCollection<StorageContentDTO> filteredContent = [];
        protected override ObservableCollection<StorageContentDTO> FilteredItemsTarget
        {
            get => FilteredContent;
            set => FilteredContent = value;
        }

        private readonly List<StorageContentDTO> allContent = [];
        protected override List<StorageContentDTO> AllItemsTarget => allContent;

        public GlobalSearchViewModel(
            ISharedInventoryService inventoryService,
            ILogger<GlobalSearchViewModel> logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService) :
            base(logger, dialogService, navigationService, notificationService)
        {
            this.inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
            EmptyStateMessage = "Search for gear, containers, or locations...";
        }

        public override async Task OnAppearingAsync()
        {
            await base.OnAppearingAsync();
            await LoadGlobalContentCommand.ExecuteAsync(null);
        }

        [RelayCommand]
        private async Task LoadGlobalContent()
        {
            await SafeExecuteAsync(async () =>
            {
                var results = await inventoryService.GetAllGlobalInventoryAsync();

                SetData(results, x => x.Name, new NaturalStringComparer());

            }, "Failed to load global inventory.");
        }

        protected override bool FilterCriterion(StorageContentDTO item, string searchTerms)
        {
            if (string.IsNullOrWhiteSpace(searchTerms)) return true;

            bool nameMatch = item.Name.Contains(searchTerms, StringComparison.OrdinalIgnoreCase);

            bool subtitleMatch = !string.IsNullOrEmpty(item.Subtitle) &&
                                 item.Subtitle.Contains(searchTerms, StringComparison.OrdinalIgnoreCase);

            bool tagMatch = item.Tags != null &&
                            item.Tags.Any(t => t.Name.Contains(searchTerms, StringComparison.OrdinalIgnoreCase));

            return nameMatch || subtitleMatch || tagMatch;
        }

        [RelayCommand]
        private async Task GoToEntityDetail(StorageContentDTO entity)
        {
            if (entity == null) return;

            await NavigationService.CloseModalAsync();

            await (entity.ContentType switch
            {
                InventoryContentType.Item => NavigationService.GoToViewItemAsync(entity.Id),
                InventoryContentType.Container => NavigationService.GoToViewContainerAsync(entity.Id),
                InventoryContentType.Location => NavigationService.GoToViewLocationAsync(entity.Id),
                _ => Task.CompletedTask
            });
        }

        protected override async Task GoBack()
        {
            await NavigationService.CloseModalAsync();
        }
    }
}