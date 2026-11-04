using Microsoft.Maui.Platform;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using MauiColor = Microsoft.Maui.Graphics.Color;
using WinBorder = Microsoft.UI.Xaml.Controls.Border;
using WinCornerRadius = Microsoft.UI.Xaml.CornerRadius;
using WinThickness = Microsoft.UI.Xaml.Thickness;

namespace GearInventoryPacking.UI.WinUI
{
    // Drawn in WinUI's own popup layer, outside MAUI's navigation stack, so a page change
    // straight after a toast can never be pushed on top of it (a MAUI popup is a modal page).
    // Only the toast itself is in the layer, so it never blocks taps elsewhere.
    public sealed class WindowsToast
    {
        private const double DistanceFromBottom = 100;

        private Popup? openToast;
        private DispatcherTimer? closeTimer;

        public void Show(string message, MauiColor backgroundColor, MauiColor textColor, TimeSpan duration)
        {
            var xamlRoot = CurrentXamlRoot();
            if (xamlRoot == null) return;

            Close();
            openToast = CreateToast(message, backgroundColor, textColor, xamlRoot);
            openToast.IsOpen = true;
            RestartCloseTimer(duration);
        }

        private static Popup CreateToast(string message, MauiColor backgroundColor, MauiColor textColor, XamlRoot xamlRoot)
        {
            var toast = new WinBorder
            {
                Background = backgroundColor.ToPlatform(),
                CornerRadius = new WinCornerRadius(10),
                Padding = new WinThickness(15, 10, 15, 10),
                IsHitTestVisible = false,
                Child = new TextBlock { Text = message, FontSize = 14, Foreground = textColor.ToPlatform() }
            };
            toast.Measure(xamlRoot.Size);

            return new Popup
            {
                XamlRoot = xamlRoot,
                Child = toast,
                HorizontalOffset = (xamlRoot.Size.Width - toast.DesiredSize.Width) / 2,
                VerticalOffset = xamlRoot.Size.Height - toast.DesiredSize.Height - DistanceFromBottom
            };
        }

        private void Close()
        {
            if (openToast != null) openToast.IsOpen = false;
            openToast = null;
        }

        private void RestartCloseTimer(TimeSpan duration)
        {
            closeTimer ??= CreateCloseTimer();
            closeTimer.Stop();
            closeTimer.Interval = duration;
            closeTimer.Start();
        }

        private DispatcherTimer CreateCloseTimer()
        {
            var timer = new DispatcherTimer();
            timer.Tick += OnCloseTimerTick;
            return timer;
        }

        private void OnCloseTimerTick(object? sender, object e)
        {
            closeTimer?.Stop();
            Close();
        }

        private static XamlRoot? CurrentXamlRoot()
        {
            var mauiWindow = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault();
            var nativeWindow = mauiWindow?.Handler?.PlatformView as Microsoft.UI.Xaml.Window;
            return nativeWindow?.Content?.XamlRoot;
        }
    }
}
