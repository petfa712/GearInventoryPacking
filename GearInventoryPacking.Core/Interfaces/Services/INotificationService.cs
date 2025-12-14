namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface INotificationService
    {
        Task ShowSnackbarAsync(string message);
        Task ShowErrorSnackbarAsync(string message);
    }
}
