using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using CommunityToolkit.Maui.Alerts;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.UI.GUIServices;

namespace GearInventoryPacking.UI.BaseViewModels
{
    public abstract partial class BaseDetailViewModel : AppViewModel, IQueryAttributable
    {
        public virtual bool CanSave => !HasErrors && IsEditing;
        public bool IsNotEditing => !IsEditing;

        protected abstract int EntityId { get; set; }
        protected abstract string EntityTypeName { get; }
        protected abstract string EntityName { get; }
        protected abstract bool IsDirty { get; }

        protected bool IsNewItem => EntityId == 0;

        [ObservableProperty]
        private int descriptionMaxLines = 3;

        [ObservableProperty]
        private bool isDescriptionExpanded;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotEditing))]
        [NotifyPropertyChangedFor(nameof(CanSave))]
        protected bool isEditing;

        protected BaseDetailViewModel(ILogger logger, IDialogService dialogService,
            INavigationService navigationService, INotificationService notificationService)
            : base(logger, dialogService, navigationService, notificationService) { }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            bool startEditing = false;
            if (query.ContainsKey("edit") && bool.TryParse(query["edit"].ToString(), out bool editMode))
            {
                startEditing = editMode;
            }

            if (query.ContainsKey("id") && int.TryParse(query["id"].ToString(), out int id))
            {
                _ = LoadLifecycleAsync(id, startEditing);
            }
        }

        protected abstract Task LoadDataAsync(int id);
        protected abstract void OnEditingModeSet(bool isEditing);
        protected abstract Task SaveAsync();
        protected abstract void UndoChanges();

        [RelayCommand]
        protected async Task CancelEdit()
        {
            if (IsDirty)
            {
                bool discard = await DialogService.ConfirmAsync(
                    "Discard Changes?",
                    "You have unsaved changes. Are you sure you want to discard them?",
                    "Discard",
                    "Keep Editing");

                if (!discard) return;
            }

            if (IsNewItem)
            {
                await GoBack();
                return;
            }

            UndoChanges();
            IsEditing = false;
        }

        [RelayCommand]
        protected virtual void Edit()
        {
            IsEditing = true;
        }

        [RelayCommand]
        protected async Task Save()
        {
            ValidateAllProperties();

            if (HasErrors)
            {
                await DialogService.ShowAlertAsync("Validation Error", "Please fix the errors before saving.");
                return;
            }

            var success = await SafeExecuteAsync(SaveAsync, $"Failed to save {EntityTypeName}.");
            if (success)
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {

                    await NotificationService.ShowSnackbarAsync($"Saved {EntityName}");
                    IsEditing = false;
                });
            }
        }

        [RelayCommand]
        protected void ToggleDescription()
        {
            IsDescriptionExpanded = !IsDescriptionExpanded;
            DescriptionMaxLines = IsDescriptionExpanded ? 100 : 3;
        }

        private async Task LoadLifecycleAsync(int id, bool startEditing)
        {
            EntityId = id;

            Logger.LogInformation($"Loading {EntityTypeName} with ID: {id}");
            var success = await SafeExecuteAsync(async () =>
            {
                if (IsNewItem)
                {
                    IsEditing = true;
                }
                else
                {
                    await LoadDataAsync(id);

                    if (startEditing) Edit();
                    else
                    {
                        IsEditing = startEditing;
                        OnEditingModeSet(IsEditing);
                    }
                }
            },
            userMessage: "Failed to load page data",
            logMessage: IsNewItem ? $"Failed to initialize new {EntityTypeName}" : $"Failed to load {EntityTypeName} with ID: {id}");

            if (!success)
            {
                Logger.LogInformation($"Loaded {EntityTypeName} with ID: {id}");
                await GoBack();
            }
        }

        partial void OnIsEditingChanged(bool value) => OnEditingModeSet(value);
    }
}