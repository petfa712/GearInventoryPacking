using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.DataTransferObjects;

namespace GearInventoryPacking.Presentation.BaseViewModels
{
    // The commands the shared content-row templates bind to. XAML can't name the generic
    // BaseContentDetailViewModel<T>, but it can name this, which keeps those bindings compiled.
    public interface IContentRowCommands
    {
        IAsyncRelayCommand<StorageContentDTO> GoToContentDetailsCommand { get; }
        IAsyncRelayCommand<StorageContentDTO> DeleteContentCommand { get; }
        IAsyncRelayCommand<StorageContentDTO> MoveContentCommand { get; }
        IAsyncRelayCommand<StorageContentDTO> ReturnContentHomeCommand { get; }
        IAsyncRelayCommand<StorageContentDTO> SendMisplacedContentHomeCommand { get; }
    }
}
