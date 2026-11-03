using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;

namespace GearInventoryPacking.UI.BaseViews;

public partial class WindowsToastPopup : Popup
{
    public WindowsToastPopup(string message)
    {
        InitializeComponent();
        MessageLabel.Text = message;

        // Auto-close logic
        _ = AutoClose();
    }

    private async Task AutoClose()
    {
        await Task.Delay(3000); // Wait 3 seconds

        // Popup v2 has no Close() of its own - the page/shell that showed it closes it,
        // and ClosePopupAsync() closes whichever popup is currently open rather than this
        // specific instance. If a newer toast already replaced this one (NotificationService
        // closes any open toast before showing the next), there's nothing left for this
        // timer to close - that's expected, not a failure, so it's swallowed rather than
        // left to fail silently as an unobserved task exception.
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (Shell.Current == null) return;

            try
            {
                await Shell.Current.ClosePopupAsync();
            }
            catch (PopupNotFoundException)
            {
            }
        });
    }
}