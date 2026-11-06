namespace GearInventoryPacking.Presentation.Services
{
    public interface IDialogService
    {
        Task<bool> ConfirmAsync(string title, string message, string accept = "Yes", string cancel = "No");
        Task<string?> PromptForTextAsync(string title, string message, string accept = "OK", string cancel = "Cancel", string placeholder = "", string initialValue = "");
        Task<string?> ChooseAsync(string title, IEnumerable<string> options, string cancel = "Cancel");
        Task<bool> ReturnContainerToHomeAsync(string entityname, string defaultPath);
        Task<bool> ReturnItemToHomeAsync(string entityname, string defaultPath);
        Task ShowAlertAsync(string title, string message, string cancel = "OK");
    }
}