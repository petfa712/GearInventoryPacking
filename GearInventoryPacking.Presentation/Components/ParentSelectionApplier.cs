using GearInventoryPacking.Presentation.Services;
using GearInventoryPacking.Presentation.Helpers;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Presentation.Components
{
    // Shared by ItemDetailViewModel and ContainersDetailViewModel: both apply a
    // returned "pick a parent container/location" selection to the same pair of
    // picker view models the same way. Not wrapped in SafeExecuteAsync: this runs
    // concurrently with LoadAsync's own fire-and-forget call from the same
    // ApplyQueryAttributes (both are called without awaiting each other), and
    // SafeExecuteAsync's IsBusy guard is set synchronously before LoadAsync's first
    // real await - wrapping this call too would make it see IsBusy already true and
    // silently no-op.
    public static class ParentSelectionApplier
    {
        public static async Task<bool> ApplyAsync(
            ContainerPickerViewModel parentContainerPicker,
            LocationPickerViewModel homeLocationPicker,
            int? parentContainerId,
            int? parentLocationId,
            ILogger logger,
            IDialogService dialogService)
        {
            try
            {
                if (parentContainerId.HasValue)
                {
                    await parentContainerPicker.HandleSelectionReturnAsync(parentContainerId.Value);

                    var containerLocationId = parentContainerPicker.SelectedContainer?.DefaultStorageLocationId;
                    homeLocationPicker.HandleSelectionReturn(containerLocationId);
                }

                if (parentLocationId.HasValue)
                {
                    homeLocationPicker.HandleSelectionReturn(parentLocationId);
                }

                return parentContainerId.HasValue || parentLocationId.HasValue;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, UserMessages.FailedToApplyParentSelection);
                await dialogService.ShowAlertAsync("Error", UserMessages.FailedToApplyParentSelection, "OK");
                return false;
            }
        }
    }
}
