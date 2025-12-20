using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.Helpers;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.BaseViewModels
{
    public abstract partial class BaseContentDetailViewModel<TEntity> : BaseDetailViewModel
        where TEntity : class
    {
        protected abstract TEntity? Entity { get; }

        private List<StorageContentDTO> visibleContentList = [];
        private List<StorageContentDTO> missingContentList = [];

        [ObservableProperty]
        private ObservableCollection<StorageContentDTO> displayContentList = [];
        [ObservableProperty]
        private string emptyStateMessage = string.Empty;
        [ObservableProperty]
        private bool isMissingTabActive = false;
        [ObservableProperty]
        private bool isListEmpty;

        protected BaseContentDetailViewModel(ILogger logger, IDialogService dialogService,
            INavigationService navigationService, INotificationService notificationService)
            : base(logger, dialogService, navigationService, notificationService) { }

        protected abstract IEnumerable<StorageContentDTO> GetVisibleContent(TEntity entity);
        protected abstract Task<IEnumerable<StorageContentDTO>> GetMissingContentAsync(TEntity entity);

        [RelayCommand]
        protected void SwitchTab(string tabName)
        {
            IsMissingTabActive = tabName == "Missing";
        }

        [RelayCommand]
        private async Task MoveContent(StorageContentDTO content)
        {
            if (content == null) return;
            await NavigationService.GoToMoveContentAsync(content.Id, content.ContentType);
        }

        protected async Task LoadContentListsAsync()
        {
            if (IsNewItem || Entity == null) return;

            Logger.LogInformation($"Loading content for {EntityTypeName} {EntityId}.");

            var visibleRaw = GetVisibleContent(Entity);
            var missingRaw = await GetMissingContentAsync(Entity);

            var naturalSort = new NaturalStringComparer();

            var sortedVisible = visibleRaw.OrderBy(x => x.Name, naturalSort).ToList();
            var sortedMissing = missingRaw.OrderBy(x => x.Name, naturalSort).ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                visibleContentList = sortedVisible;
                missingContentList = sortedMissing;

                UpdateContentList();
            });

            Logger.LogInformation($"Loaded {visibleContentList.Count} items.");
        }

        partial void OnIsMissingTabActiveChanged(bool value) => UpdateContentList();

        protected override void OnEditingModeSet(bool value)
        {
            UpdateContentList();
        }

        private void UpdateContentList()
        {
            if (IsEditing)
            {
                DisplayContentList.Clear();
                IsListEmpty = false;
                return;
            }

            if(IsMissingTabActive)
            {
                DisplayContentList = new ObservableCollection<StorageContentDTO>(missingContentList);
            }
            else
            {
                DisplayContentList = new ObservableCollection<StorageContentDTO>(visibleContentList);
            }

            EmptyStateMessage = UserMessages.GetEmptyStateMessage("contents", IsMissingTab: IsMissingTabActive);
            IsListEmpty = DisplayContentList.Count == 0;
        }
    }
}