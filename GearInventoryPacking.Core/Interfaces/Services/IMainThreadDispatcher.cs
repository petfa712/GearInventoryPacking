namespace GearInventoryPacking.Core.Interfaces.Services
{
    // CLAUDE.md names the dispatcher as one of the Presentation-layer UI abstractions -
    // view models marshal onto the UI thread through this, never through MAUI's
    // MainThread directly.
    public interface IMainThreadDispatcher
    {
        void Post(Action action);
        Task InvokeAsync(Action action);
        Task InvokeAsync(Func<Task> action);
    }
}
