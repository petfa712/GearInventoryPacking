namespace GearInventoryPacking.Presentation.Services
{
    public interface INotificationService
    {
        Task ShowSnackbarAsync(string message);
        Task ShowErrorSnackbarAsync(string message);
    }
}
