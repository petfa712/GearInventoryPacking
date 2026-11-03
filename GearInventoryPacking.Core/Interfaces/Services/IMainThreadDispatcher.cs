namespace GearInventoryPacking.Core.Interfaces.Services
{
    // CLAUDE.md names the dispatcher as one of the Presentation-layer UI abstractions -
    // view models marshal onto the UI thread through this, never through MAUI's
    // MainThread directly. Living here in Core.Interfaces.Services alongside
    // INavigationService/INotificationService/IDebounceService is temporary: all four
    // move together once the Presentation project is physically split out.
    public interface IMainThreadDispatcher
    {
        void Post(Action action);
        Task InvokeAsync(Action action);
        Task InvokeAsync(Func<Task> action);
    }
}
