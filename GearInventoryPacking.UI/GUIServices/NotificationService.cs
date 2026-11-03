using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;
using GearInventoryPacking.Presentation.Services;
using GearInventoryPacking.UI.BaseViews;
using Font = Microsoft.Maui.Font;

namespace GearInventoryPacking.UI.GUIServices
{
    public class NotificationService : INotificationService
    {
        private static readonly TimeSpan ToastDuration = TimeSpan.FromSeconds(3);

        // Registered as a singleton, so this tracks "the current app-wide toast" across
        // calls. Needed because Popup v2's ClosePopupAsync() closes whichever popup is
        // open rather than a specific instance - without this, an older toast's own
        // close timer could fire after a newer toast replaced it and close that one
        // instead.
        private CancellationTokenSource? activeWindowsToastCts;

        public async Task ShowSnackbarAsync(string message)
        {
            var backgroundColor = GetColorFromResource("PrimaryColor", fallback: Colors.DarkSlateGray);
            var textColor = GetColorFromResource("TextInverseColor", fallback: Colors.White);

            var options = new SnackbarOptions
            {
                BackgroundColor = backgroundColor,
                TextColor = textColor,
                ActionButtonTextColor = textColor,
                CornerRadius = new CornerRadius(10),
                Font = Font.SystemFontOfSize(14)
            };

            await ShowSnackbarInternal(message, options);
        }

        public async Task ShowErrorSnackbarAsync(string message)
        {
            var backgroundColor = GetColorFromResource("DangerColor", fallback: Colors.DarkRed);
            var textColor = GetColorFromResource("TextInverseColor", fallback: Colors.White);

            var options = new SnackbarOptions
            {
                BackgroundColor = backgroundColor,
                TextColor = textColor,
                ActionButtonTextColor = textColor,
                CornerRadius = new CornerRadius(10),
                Font = Font.SystemFontOfSize(14)
            };

            await ShowSnackbarInternal(message, options);
        }

        private async Task ShowSnackbarInternal(string message, SnackbarOptions options)
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                if (OperatingSystem.IsWindows())
                {
                    await ShowWindowsToastAsync(message);
                }
                else
                {
                    var snackbar = Snackbar.Make(
                        message,
                        action: null,
                        actionButtonText: "OK",
                        duration: ToastDuration,
                        visualOptions: options,
                        anchor: Shell.Current);

                    await snackbar.Show();
                }
            });
        }

        // Shows a toast and, independently of this call returning, waits ToastDuration
        // before closing it - cancelling whatever toast was still pending close first,
        // so an older toast never closes a newer one out from under it.
        private async Task ShowWindowsToastAsync(string message)
        {
            if (Shell.Current == null) return;

            activeWindowsToastCts?.Cancel();
            await CloseAnyOpenPopupAsync();

            var cts = new CancellationTokenSource();
            activeWindowsToastCts = cts;

            Shell.Current.ShowPopup(new WindowsToastPopup(message));

            _ = CloseAfterDelayAsync(cts);
        }

        private async Task CloseAfterDelayAsync(CancellationTokenSource cts)
        {
            try
            {
                await Task.Delay(ToastDuration, cts.Token);
            }
            catch (OperationCanceledException)
            {
                return; // A newer toast has already taken over closing.
            }

            if (activeWindowsToastCts == cts)
            {
                await CloseAnyOpenPopupAsync();
            }
        }

        // Best-effort cleanup: there may be nothing open to close, or the topmost modal
        // may not be a popup at all. Either way, a failure here isn't actionable.
        private static async Task CloseAnyOpenPopupAsync()
        {
            if (Shell.Current == null) return;

            try
            {
                await Shell.Current.ClosePopupAsync();
            }
            catch (Exception)
            {
            }
        }

        private Color GetColorFromResource(string key, Color fallback)
        {
            if (App.Current?.Resources == null) return fallback;

            if (App.Current.Resources.TryGetValue(key, out var value))
            {
                if (value is Color color) return color;
            }

            return fallback;
        }
    }
}