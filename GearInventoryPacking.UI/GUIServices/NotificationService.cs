using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using GearInventoryPacking.Presentation.Services;
using Font = Microsoft.Maui.Font;

namespace GearInventoryPacking.UI.GUIServices
{
    public class NotificationService : INotificationService
    {
        private static readonly TimeSpan ToastDuration = TimeSpan.FromSeconds(3);

#if WINDOWS
        private readonly WinUI.WindowsToast windowsToast = new();
#endif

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

        private Task ShowSnackbarInternal(string message, SnackbarOptions options)
            => MainThread.InvokeOnMainThreadAsync(() => ShowOnCurrentPlatformAsync(message, options));

#if WINDOWS
        private Task ShowOnCurrentPlatformAsync(string message, SnackbarOptions options)
        {
            windowsToast.Show(message, options.BackgroundColor, options.TextColor, ToastDuration);
            return Task.CompletedTask;
        }
#else
        private Task ShowOnCurrentPlatformAsync(string message, SnackbarOptions options)
            => Snackbar.Make(
                message,
                action: null,
                actionButtonText: "OK",
                duration: ToastDuration,
                visualOptions: options,
                anchor: Shell.Current).Show();
#endif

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