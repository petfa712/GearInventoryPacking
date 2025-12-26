namespace GearInventoryPacking.UI.GUIServices
{
    public class DialogService : IDialogService
    {
        public Task ShowAlertAsync(string title, string message, string buttonLabel = "OK")
        {
            return Shell.Current.DisplayAlert(title, message, buttonLabel);
        }

        public Task<bool> ConfirmAsync(string title, string message, string accept = "Yes", string cancel = "No")
        {
            return Shell.Current.DisplayAlert(title, message, accept, cancel);
        }

        public Task<bool> ReturnToHomeAsync(string entityname, string defaultPath)
        {
            return Shell.Current.DisplayAlert("Return Home?", $"Move '{entityname}' and any content back to its default location '{defaultPath}'.", "Yes", "No");
        }
    }
}