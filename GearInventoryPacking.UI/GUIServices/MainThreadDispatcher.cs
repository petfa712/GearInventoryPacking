using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.UI.GUIServices
{
    // The only place a view model's main-thread marshaling reaches MAUI's MainThread.
    // (NotificationService, WindowsToastPopup, and the pages' own Cancel-edit handlers
    // are UI-layer code in their own right and are free to call MainThread directly.)
    public class MainThreadDispatcher : IMainThreadDispatcher
    {
        public void Post(Action action) => MainThread.BeginInvokeOnMainThread(action);

        public Task InvokeAsync(Action action) => MainThread.InvokeOnMainThreadAsync(action);

        public Task InvokeAsync(Func<Task> action) => MainThread.InvokeOnMainThreadAsync(action);
    }
}
