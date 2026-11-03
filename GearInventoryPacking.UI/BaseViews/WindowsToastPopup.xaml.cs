using CommunityToolkit.Maui.Views;

namespace GearInventoryPacking.UI.BaseViews;

// Pure content - NotificationService owns the whole show/wait/close lifecycle (and the
// cancellation that lets a newer toast pre-empt an older one's close), since Popup v2's
// ClosePopupAsync() closes whichever popup is open rather than a specific instance.
public partial class WindowsToastPopup : Popup
{
    public WindowsToastPopup(string message)
    {
        InitializeComponent();
        MessageLabel.Text = message;
    }
}
