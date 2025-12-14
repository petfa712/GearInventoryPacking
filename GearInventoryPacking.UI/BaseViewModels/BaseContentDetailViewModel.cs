using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Helpers;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.BaseViewModels
{
    public abstract partial class BaseContentDetailViewModel : BaseDetailViewModel
    {
        private List<StorageContentDTO> currentContentList = [];
        private List<StorageContentDTO> missingContentList = [];

        [ObservableProperty]
        private ObservableCollection<StorageContentDTO> displayContentList = [];

        [ObservableProperty]
        private bool isMissingTabActive = false;

        protected BaseContentDetailViewModel(ILogger logger, IDialogService dialogService, INotificationService notificationService)
            : base(logger, dialogService, notificationService) { }

        protected abstract Task<IEnumerable<StorageContentDTO>> GetCurrentContentAsync(int id);
        protected abstract Task<IEnumerable<StorageContentDTO>> GetMissingContentAsync(int id);

        [RelayCommand]
        protected void SwitchTab(string tabName)
        {
            IsMissingTabActive = tabName == "Missing";
        }

        protected async Task RefreshContentListsAsync()
        {
            if (IsNewItem) return;

            Logger.LogInformation($"Loading content for {EntityTypeName} {EntityId}.");

            var currentRaw = await GetCurrentContentAsync(EntityId);
            var missingRaw = await GetMissingContentAsync(EntityId);

            var naturalSort = new NaturalStringComparer();

            var sortedCurrent = currentRaw.OrderBy(x => x.Name, naturalSort).ToList();
            var sortedMissing = missingRaw.OrderBy(x => x.Name, naturalSort).ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                currentContentList = sortedCurrent;
                missingContentList = sortedMissing;

                UpdateContentList(); // This touches the ObservableCollection!
            });

            Logger.LogInformation($"Loaded {currentContentList.Count} items.");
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
                return;
            }

            DisplayContentList = IsMissingTabActive
                ? new ObservableCollection<StorageContentDTO>(missingContentList)
                : new ObservableCollection<StorageContentDTO>(currentContentList);
        }
    }
}