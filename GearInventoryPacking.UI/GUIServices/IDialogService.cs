public interface IDialogService
{
    Task<bool> ConfirmAsync(string title, string message, string accept = "Yes", string cancel = "No");
    Task<bool> ReturnToHomeAsync(string entityname, string defaultPath);
    Task ShowAlertAsync(string title, string message, string cancel = "OK");
}