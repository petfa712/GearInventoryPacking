using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.UI.Components
{
    // Shared by ItemDetailViewModel and ContainersDetailViewModel: both apply a
    // returned "pick a parent container/location" selection to the same pair of
    // picker view models the same way, differing only in what counts as "a new entity".
    public static class ParentSelectionApplier
    {
        public static async Task ApplyAsync(
            ContainerPickerViewModel parentContainerPicker,
            LocationPickerViewModel homeLocationPicker,
            int? parentContainerId,
            int? parentLocationId,
            bool isNewEntity,
            Action<bool> orIntoGoBackAfterSave,
            ILogger logger,
            string failureLogMessage)
        {
            // Not wrapped in SafeExecuteAsync: this runs concurrently with LoadAsync's own
            // fire-and-forget call from the same ApplyQueryAttributes (both are called
            // without awaiting each other), and SafeExecuteAsync's IsBusy guard is set
            // synchronously before LoadAsync's first real await - wrapping this call too
            // would make it see IsBusy already true and silently no-op.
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

                if (parentContainerId.HasValue || parentLocationId.HasValue)
                {
                    orIntoGoBackAfterSave(isNewEntity);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, failureLogMessage);
            }
        }
    }
}
