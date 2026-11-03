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
                    var popup = new WindowsToastPopup(message);
                    Shell.Current.ShowPopup(popup);
                }
                else
                {
                    var snackbar = Snackbar.Make(
                        message,
                        action: null,
                        actionButtonText: "OK",
                        duration: TimeSpan.FromSeconds(3),
                        visualOptions: options,
                        anchor: CurrentPage);

                    await snackbar.Show();
                }
            });
        }

        // Application.MainPage is obsolete in favor of the owning window's Page.
        private static Page? CurrentPage => App.Current?.Windows.FirstOrDefault()?.Page;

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