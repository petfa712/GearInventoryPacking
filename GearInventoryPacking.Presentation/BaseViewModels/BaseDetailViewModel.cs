using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Extensions;

namespace GearInventoryPacking.Presentation.BaseViewModels
{
    public abstract partial class BaseDetailViewModel(ILogger logger, IDialogService dialogService,
        INavigationService navigationService, INotificationService notificationService, IMainThreadDispatcher dispatcher)
        : AppViewModel(logger, dialogService, navigationService, notificationService, dispatcher)
    {
        public virtual bool CanSave => !HasErrors && IsEditing;
        public bool IsNotEditing => !IsEditing;
        public bool IsDeleteVisible => IsEditing && !IsNewItem;

        // The page's own IQueryAttributable implementation needs this as the fallback
        // for navigations that don't carry an entity id of their own (e.g. returning
        // from the parent-container picker after this entity was saved for the first
        // time) - EntityId itself stays protected since nothing else outside the view
        // model should be setting it.
        public int CurrentEntityId => EntityId;

        // Shell re-applies a page's navigation data when navigating back to it (e.g. from
        // the parent picker); reloading an entity mid-edit would discard unsaved changes.
        public bool IsEditingEntity(int entityId) => IsEditing && EntityId == entityId;

        protected abstract int EntityId { get; set; }
        protected abstract InventoryContentType EntityType { get; }
        protected abstract string EntityName { get; }
        protected abstract bool IsDirty { get; }

        protected bool IsNewItem => EntityId == 0;

        [ObservableProperty]
        private int descriptionMaxLines = 3;

        [ObservableProperty]
        private bool isDescriptionExpanded = false;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotEditing))]
        [NotifyPropertyChangedFor(nameof(CanSave))]
        protected bool isEditing;

        protected abstract Task LoadDataAsync(int id);
        protected virtual void OnEditingModeSet(bool isEditing)
        {
            OnPropertyChanged(nameof(IsDeleteVisible));
        }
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

            var entityTypeString = EntityType.GetDescription();
            var success = await SafeExecuteAsync(SaveAsync, $"Failed to save {entityTypeString}.");
            if (success)
            {
                await Dispatcher.InvokeAsync(async () =>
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

        // The page's own IQueryAttributable implementation parses the MAUI navigation
        // query dictionary and calls this - no MAUI type needs to appear here.
        public virtual async Task LoadAsync(int id, bool startEditing)
        {
            EntityId = id;

            var entityTypeString = EntityType.GetDescription();

            Logger.LogInformation("Loading {entityTypeString} with ID: {id}", entityTypeString, id);
            var success = await SafeExecuteAsync(async () =>
            {
                    await LoadDataAsync(id);

                    if (startEditing) Edit();
                    else
                    {
                        IsEditing = startEditing;
                        OnEditingModeSet(IsEditing);
                    }
            },
            userMessage: "Failed to load page data",
            logMessage: IsNewItem ? $"Failed to initialize new {entityTypeString}" : $"Failed to load {entityTypeString} with ID: {id}");

            if (!success)
            {
                Logger.LogInformation("Loaded {entityTypeString} with ID: {id}",entityTypeString, id);
                await GoBack();
            }
        }

        partial void OnIsEditingChanged(bool value) => OnEditingModeSet(value);
    }
}