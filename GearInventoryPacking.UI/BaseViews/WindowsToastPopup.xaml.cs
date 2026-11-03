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

        // Popup v2 has no Close() of its own - the page/shell that showed it closes it.
        await MainThread.InvokeOnMainThreadAsync(async () => await Shell.Current.ClosePopupAsync());
    }
}