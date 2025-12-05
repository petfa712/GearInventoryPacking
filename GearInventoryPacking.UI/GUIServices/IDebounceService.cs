
namespace GearInventoryPacking.UI.GUIServices
{
    public interface IDebounceService
    {
        IDispatcherTimer CreateSyncDebounceTimer(TimeSpan interval, Action syncAction);
        IDispatcherTimer CreateAsyncDebounceTimer(TimeSpan interval, Func<Task> asyncAction);
    }
}