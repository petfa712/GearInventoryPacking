using GearInventoryPacking.Presentation.Components;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.Presentation.Extensions
{
    public static class ObservableCollectionExtensions
    {   

        public static void SyncGroupsWithBulkItems<TGroup, TItem, TKey>(
            this ObservableCollection<TGroup> self,
            IList<TGroup> targetGroups,
            Func<TGroup, TKey> keySelector)
            where TGroup : BulkObservableCollection<TItem>
        {
            // 1. Remove groups that no longer exist
            var targetKeys = new HashSet<TKey>(targetGroups.Select(keySelector));
            for (int i = self.Count - 1; i >= 0; i--)
            {
                if (!targetKeys.Contains(keySelector(self[i])))
                    self.RemoveAt(i);
            }

            // 2. Add, move, and bulk-replace inner items
            for (int i = 0; i < targetGroups.Count; i++)
            {
                var targetGroup = targetGroups[i];
                var targetKey = keySelector(targetGroup);

                var existingGroup = self.FirstOrDefault(g =>
                    EqualityComparer<TKey>.Default.Equals(keySelector(g), targetKey));

                if (existingGroup == null)
                {
                    self.Insert(i, targetGroup);
                }
                else
                {
                    // One Reset notification for the inner list
                    existingGroup.ReplaceAll(targetGroup);

                    int oldIndex = self.IndexOf(existingGroup);
                    if (oldIndex != i)
                        self.Move(oldIndex, i);
                }
            }
        }
    }
}