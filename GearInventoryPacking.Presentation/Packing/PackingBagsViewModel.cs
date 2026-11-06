using CommunityToolkit.Mvvm.Input;
using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Presentation.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Presentation.Packing
{
    // The step between Gather and Pack: lay out the bags before packing into them.
    public partial class PackingBagsViewModel(
        IPackingListService packingListService,
        IStorageContainerService containerService,
        ILogger<PackingBagsViewModel> logger,
        IDialogService dialogService,
        INavigationService navigationService,
        INotificationService notificationService,
        IMainThreadDispatcher dispatcher)
        : BasePackingBagsViewModel(packingListService, containerService, logger, dialogService, navigationService, notificationService, dispatcher)
    {
        [RelayCommand]
        private Task StartPacking() => NavigationService.GoToPackingPackAsync(PackingListId);
    }
}
