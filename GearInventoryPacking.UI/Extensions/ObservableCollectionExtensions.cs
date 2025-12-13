using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Extensions
{
    public static class ObservableCollectionExtensions
    {
        /// <summary>
        /// Synchronizes an ObservableCollection to match the target list exactly
        /// (Order, Count, and Items) with minimal UI updates.
        /// </summary>
        public static void SyncExact<T>(this ObservableCollection<T> self, IList<T> target)
        {
            // 1. Remove items that are not in the target
            for (int i = self.Count - 1; i >= 0; i--)
            {
                if (!target.Contains(self[i]))
                {
                    self.RemoveAt(i);
                }
            }

            // 2. Add or Move items to match the target order
            for (int i = 0; i < target.Count; i++)
            {
                var item = target[i];

                // Case A: We are appending new items at the end
                if (i >= self.Count)
                {
                    self.Add(item);
                    continue;
                }

                // Case B: Item is already in correct place
                if (EqualityComparer<T>.Default.Equals(self[i], item))
                {
                    continue;
                }

                // Case C: Item exists but is in wrong spot -> Move it
                int oldIndex = self.IndexOf(item);
                if (oldIndex >= 0)
                {
                    self.Move(oldIndex, i);
                }
                // Case D: Item is new -> Insert it
                else
                {
                    self.Insert(i, item);
                }
            }
        }
    }
}