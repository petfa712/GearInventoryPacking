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
        await MainThread.InvokeOnMainThreadAsync(() => Close());
    }
}