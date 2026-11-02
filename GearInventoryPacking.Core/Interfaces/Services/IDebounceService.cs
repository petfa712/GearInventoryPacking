namespace GearInventoryPacking.Core.Interfaces.Services
{
    // A running debounce timer. A caller restarts it (Stop then Start) on every change
    // and lets it fire once nothing has changed for the configured interval.
    public interface IDebounceHandle
    {
        void Start();
        void Stop();
    }

    public interface IDebounceService
    {
        IDebounceHandle CreateSyncDebounceTimer(TimeSpan interval, Action syncAction);
        IDebounceHandle CreateAsyncDebounceTimer(TimeSpan interval, Func<Task> asyncAction);
    }
}
