using System.Collections.Generic;
using System.Linq;

namespace GearInventoryPacking.UI.Helpers
{
    /// <summary>
    /// Helper to track selection state across navigation. 
    /// Handles "Quick Add" scenarios by detecting new items (via ID auto-increment) 
    /// or restoring the original selection if the user cancelled.
    /// </summary>
    /// <typeparam name="T">The type of the entity (e.g. StorageLocation)</typeparam>
    public class SmartSelectionTracker<T>
    {
        private readonly Func<T, int> idSelector;
        private bool isReturningFromAdd;
        private int maxIdSnapshot;
        private int? originalSelectionId;

        public SmartSelectionTracker(Func<T, int> idSelector)
        {
            this.idSelector = idSelector;
        }
        public void BeginTracking(IEnumerable<T> currentList, T? currentSelection)
        {
            isReturningFromAdd = true;

            originalSelectionId = currentSelection != null ? idSelector(currentSelection) : null;

            if (currentList != null && currentList.Any())
            {
                maxIdSnapshot = currentList.Max(item => idSelector(item));
            }
            else
            {
                maxIdSnapshot = 0;
            }
        }

        /// <summary>
        /// Call this in OnAppearing. It analyzes the fresh list and decides what should be selected.
        /// </summary>
        /// <param name="freshList">The newly reloaded list from the database.</param>
        /// <returns>The item to select. Returns null if nothing should be selected.</returns>
        public T? ResolveSelection(IEnumerable<T> freshList)
        {
            if (!isReturningFromAdd)
            {
                return RestoreOriginal(freshList);
            }

            isReturningFromAdd = false;

            var newestItem = freshList.MaxBy(item => idSelector(item));
            int currentMax = newestItem != null ? idSelector(newestItem) : 0;

            if (newestItem != null && currentMax > maxIdSnapshot)
            {
                return newestItem;
            }

            return RestoreOriginal(freshList);
        }

        private T? RestoreOriginal(IEnumerable<T> list)
        {
            if (originalSelectionId.HasValue)
            {
                return list.FirstOrDefault(item => idSelector(item) == originalSelectionId.Value);
            }
            return default;
        }
    }
}