using GearInventoryPacking.Presentation.Services;

namespace GearInventoryPacking.UI.GUIServices
{
    public class DialogService : IDialogService
    {
        public Task ShowAlertAsync(string title, string message, string buttonLabel = "OK")
        {
            return Shell.Current.DisplayAlertAsync(title, message, buttonLabel);
        }

        public Task<bool> ConfirmAsync(string title, string message, string accept = "Yes", string cancel = "No")
        {
            return Shell.Current.DisplayAlertAsync(title, message, accept, cancel);
        }

        public Task<string?> PromptForTextAsync(string title, string message, string accept = "OK", string cancel = "Cancel", string placeholder = "", string initialValue = "")
        {
            return Shell.Current.DisplayPromptAsync(title, message, accept, cancel, placeholder, initialValue: initialValue);
        }

        // Null when the user cancels or taps outside the sheet.
        public async Task<string?> ChooseAsync(string title, IEnumerable<string> options, string cancel = "Cancel")
        {
            var choice = await Shell.Current.DisplayActionSheetAsync(title, cancel, null, [.. options]);
            return choice == cancel ? null : choice;
        }

        public Task<bool> ReturnContainerToHomeAsync(string entityname, string defaultPath)
        {
            return Shell.Current.DisplayAlertAsync("Return Home?", $"Move '{entityname}' and any content back to its default location '{defaultPath}'.", "Yes", "No");
        }

        public Task<bool> ReturnItemToHomeAsync(string entityname, string defaultPath)
        {
            return Shell.Current.DisplayAlertAsync("Return Home?", $"Move '{entityname}' back to its default location '{defaultPath}'.", "Yes", "No");
        }
    }
}