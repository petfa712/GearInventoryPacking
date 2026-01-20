using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.UI.BaseViewModels
{
    public abstract partial class AppViewModel : ObservableValidator
    {
        protected readonly ILogger Logger;
        protected readonly IDialogService DialogService;
        protected readonly INavigationService NavigationService;
        protected readonly INotificationService NotificationService;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotBusy))]
        private bool isBusy;

        [ObservableProperty]
            private bool isSettingsOpen = false;

        [RelayCommand]
        private void ToggleSettings() => IsSettingsOpen = !IsSettingsOpen;

        public bool IsNotBusy => !IsBusy;

        protected AppViewModel(ILogger logger,
            IDialogService dialogService,
            INavigationService navigationService,
            INotificationService notificationService)
        {
            Logger = logger ?? throw new ArgumentNullException(nameof(logger));
            DialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            NavigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
            NotificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));

        }

        public virtual Task OnAppearingAsync()
        {
            return Task.CompletedTask;
        }

        // --- The "Plumbing" (Shared by Lists and Details) ---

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

                if (!string.IsNullOrEmpty(specificMessage))
                {
                    await Shell.Current.DisplayAlert("Notice", specificMessage, "OK");
                }
                else
                {
                    await DialogService.ShowAlertAsync("Error", userMessage, "OK");
                }
                return false;
            }
            finally
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    IsBusy = false;
                });
            }
        }

        /// <summary>
        /// The "Orchestrator". It doesn't know WHAT it's deleting, 
        /// it just knows HOW to delete (Ask -> Check -> Act).
        /// </summary>
        protected async Task DeleteEntityAsync<T>(
            T entity,
            string name,
            int id,
            Func<T, bool>? hasContentCheck, // Optional Rule
            Func<T, Task> deleteAction,           // The API Call
            Action? onSuccess = null)             // UI Refresh
        {
            if(entity == null)
            {
                await DialogService.ShowAlertAsync("Error", "An unexpected error occured during deletion.");
                Logger.LogError($"Failed to delete {typeof(T).Name} with ID {id}");
                return;
            }

            // 1. Check Content (If rule exists)
            if (hasContentCheck != null && hasContentCheck(entity))
            {
                await DialogService.ShowAlertAsync("Can not Delete", $"{name} has content and can not be deleted.");
                return;
            }

            // 2. Confirm

            // 3. Act
            await SafeExecuteAsync(async () =>
            {
                if (!await DialogService.ConfirmAsync("Confirm", $"Delete {name}?")) return;

                Logger.LogInformation($"Deleting {typeof(T).Name}  {name} with ID: {id}.");
                await deleteAction(entity);
                Logger.LogInformation($"Deleted {typeof(T).Name} {name} with ID: {id}.");

                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await NotificationService.ShowSnackbarAsync($"{name} deleted");
                    onSuccess?.Invoke();
                });

            }, "An unexpected error occured during deletion.",
            $"Failed to delete {typeof(T).Name} with ID {id}");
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
                await NavigationService.CloseModalAsync();
            }
            else
            {
                await NavigationService.GoBackAsync();
            }
        }
    }
}