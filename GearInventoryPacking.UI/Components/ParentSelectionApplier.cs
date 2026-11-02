using GearInventoryPacking.UI.GUIServices;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.UI.Components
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
        private const string FailureMessage = "Failed to apply the selected parent container or location.";

        public static async Task<bool> ApplyAsync(
            ContainerPickerViewModel parentContainerPicker,
            LocationPickerViewModel homeLocationPicker,
            int? parentContainerId,
            int? parentLocationId,
            ILogger logger,
            IDialogService dialogService)
        {
            bool appliedSelection = false;

            try
            {
                if (parentContainerId.HasValue)
                {
                    await parentContainerPicker.HandleSelectionReturnAsync(parentContainerId.Value);

                    var containerLocationId = parentContainerPicker.SelectedContainer?.DefaultStorageLocationId;
                    homeLocationPicker.HandleSelectionReturn(containerLocationId);

                    appliedSelection = true;
                }

                if (parentLocationId.HasValue)
                {
                    homeLocationPicker.HandleSelectionReturn(parentLocationId);

                    appliedSelection = true;
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, FailureMessage);
                await dialogService.ShowAlertAsync("Error", FailureMessage, "OK");
                return false;
            }

            return appliedSelection;
        }
    }
}
