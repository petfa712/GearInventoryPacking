using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.UI.GUIServices
{
    // The only place MAUI's MainThread is allowed to appear.
    public class MainThreadDispatcher : IMainThreadDispatcher
    {
        public void Post(Action action) => MainThread.BeginInvokeOnMainThread(action);

        public Task InvokeAsync(Action action) => MainThread.InvokeOnMainThreadAsync(action);

        public Task InvokeAsync(Func<Task> action) => MainThread.InvokeOnMainThreadAsync(action);
    }
}
