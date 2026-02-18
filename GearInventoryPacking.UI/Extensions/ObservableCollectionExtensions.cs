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

        public static void SyncGroupsExact<TGroup, TItem, TKey>(
            this ObservableCollection<TGroup> self,
            IList<TGroup> targetGroups,
            Func<TGroup, TKey> keySelector)
            where TGroup : ObservableCollection<TItem>
        {
            // 1. Remove groups that no longer exist in the target (e.g., no more containers match search)
            var targetKeys = new HashSet<TKey>(targetGroups.Select(keySelector));
            for (int i = self.Count - 1; i >= 0; i--)
            {
                if (!targetKeys.Contains(keySelector(self[i])))
                {
                    self.RemoveAt(i);
                }
            }

            // 2. Add, Move, and Deep-Sync groups
            for (int i = 0; i < targetGroups.Count; i++)
            {
                var targetGroup = targetGroups[i];
                var targetKey = keySelector(targetGroup);

                // Find if we already have a group with this Key (e.g., Name == "Containers")
                var existingGroup = self.FirstOrDefault(g => EqualityComparer<TKey>.Default.Equals(keySelector(g), targetKey));

                if (existingGroup == null)
                {
                    // Case A: Group doesn't exist at all -> Insert it
                    self.Insert(i, targetGroup);
                }
                else
                {
                    // Case B: Group exists! -> DEEP SYNC its inner items
                    existingGroup.SyncExact(targetGroup);

                    // Ensure the outer group is in the correct order
                    int oldIndex = self.IndexOf(existingGroup);
                    if (oldIndex != i)
                    {
                        self.Move(oldIndex, i);
                    }
                }
            }
        }
    }
}