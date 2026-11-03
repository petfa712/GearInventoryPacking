using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
using GearInventoryPacking.Core.Extensions;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Presentation.BaseViewModels
{
    public abstract partial class AppViewModel(ILogger logger,
        IDialogService dialogService,
        INavigationService navigationService,
        INotificationService notificationService,
        IMainThreadDispatcher dispatcher) : ObservableValidator
    {
        protected readonly ILogger Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        protected readonly IDialogService DialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
        protected readonly INavigationService NavigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
        protected readonly INotificationService NotificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        protected readonly IMainThreadDispatcher Dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotBusy))]
        private bool isBusy;

        [ObservableProperty]
            private bool isSettingsOpen = false;

        [RelayCommand]
        private void ToggleSettings() => IsSettingsOpen = !IsSettingsOpen;

        public bool IsNotBusy => !IsBusy;

        public virtual Task OnAppearingAsync()
        {
            return Task.CompletedTask;
        }

        protected async Task<bool> SafeExecuteAsync(
            Func<Task> action,
            string userMessage,
            string? logMessage = null)
        {
            if (IsBusy) return false;
            try
            {
                IsBusy = true;
                await action();
                return true;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, logMessage ?? userMessage);

                string? specificMessage = EvaluateException(ex);

                var uiMessage = EvaluateException(ex) ?? userMessage;
                await DialogService.ShowAlertAsync("Error", uiMessage, "OK");
                return false;
            }
            finally
            {
                Dispatcher.Post(() =>
                {
                    IsBusy = false;
                });
            }
        }

        /// <summary>
        /// The "Orchestrator". It doesn't know WHAT it's deleting, 
        /// it just knows HOW to delete (Ask -> Check -> Act).
        /// </summary>
        protected async Task DeleteEntityAsync(
            string name,
            int id,
            string contentType,
            Func<int, Task<bool>>? hasContentCheck,
            Func<int, Task> deleteAction,
            Action? onSuccess = null)
        {
            if (hasContentCheck != null && await hasContentCheck(id))
            {
                await DialogService.ShowAlertAsync("Can not Delete", $"{name} has content and can not be deleted.");
                return;
            }

            await SafeExecuteAsync(async () =>
            {
                if (!await DialogService.ConfirmAsync("Confirm", $"Delete {name}?")) return;

                Logger.LogInformation("Deleting {contentType} {name} with ID: {id}.", contentType, name, id);
                await deleteAction(id);
                Logger.LogInformation("Deleted {contentType} {name} with ID: {id}.", contentType, name, id);

                await Dispatcher.InvokeAsync(async () =>
                {
                    await NotificationService.ShowSnackbarAsync($"{name} deleted");
                    onSuccess?.Invoke();
                });

            }, "An unexpected error occured during deletion.",
            $"Failed to delete {contentType} with ID {id}");
        }

        // Pass null for whichever service the caller doesn't have; a content type with
        // no matching service is a no-op, same as a content type the screen never shows.
        protected async Task DeleteContentAsync(
            StorageContentDTO content,
            IStorageLocationService? locationService,
            IStorageContainerService? containerService,
            IItemService? itemService,
            Action onSyncLists)
        {
            if (content == null) return;

            Func<int, Task<bool>>? hasContentCheck = null;
            Func<int, Task> deleteAction;
            string contentTypeDescription;

            switch (content.ContentType)
            {
                case InventoryContentType.Location when locationService != null:
                    hasContentCheck = id => locationService.DoesLocationHaveContentAsync(id);
                    deleteAction = id => locationService.DeleteLocationAsync(id);
                    contentTypeDescription = InventoryContentType.Location.GetDescription();
                    break;
                case InventoryContentType.Container when containerService != null:
                    hasContentCheck = id => containerService.DoesContainerHaveContentAsync(id);
                    deleteAction = id => containerService.DeleteContainerAsync(id);
                    contentTypeDescription = InventoryContentType.Container.GetDescription();
                    break;
                case InventoryContentType.Item when itemService != null:
                    deleteAction = id => itemService.DeleteItemAsync(id);
                    contentTypeDescription = InventoryContentType.Item.GetDescription();
                    break;
                default:
                    return;
            }

            await DeleteEntityAsync(content.Name, content.Id, contentTypeDescription, hasContentCheck, deleteAction, onSuccess: onSyncLists);
        }

        protected virtual string? EvaluateException(Exception ex)
        {
            return null;
        }

        // Shared Navigation Helper
        [RelayCommand]
        protected virtual async Task GoBack()
        {
            if (IsSettingsOpen)
            {
                IsSettingsOpen = false;
            }
            else
            {
                await NavigationService.GoBackAsync();
            }
        }
    }
}