using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Core.Domain.Packing
{
    // A piece of inventory a packing list involves: where it is now, and the real container
    // packing puts it in (null when packing doesn't put it in one).
    public record PackedContent(InventoryContentType ContentType, int ContentId, int? CurrentContainerId, int? RealContainerId);

    // Where packing puts things in inventory. A packed entry's item goes in the real
    // container of its bag. A bag linked to a storage container is that container; a
    // packing-only bag is wherever it has itself been packed. A bag inside another bag only
    // counts as being in it once it is ticked packed, and then its storage container goes
    // in the outer bag's real container too.
    public static class PackingPlacement
    {
        public static Dictionary<(InventoryContentType, int), PackedContent> Of(PackingList list)
        {
            var bagsById = list.Containers.ToDictionary(bag => bag.Id);
            var placements = new Dictionary<(InventoryContentType, int), PackedContent>();

            foreach (var entry in list.Entries)
            {
                if (entry.InventoryItemId is not int itemId) continue;

                var content = new PackedContent(InventoryContentType.Item, itemId, entry.InventoryItem?.CurrentContainerId, RealContainerOf(entry, bagsById));
                placements.TryAdd((content.ContentType, content.ContentId), content);
            }

            foreach (var bag in list.Containers)
            {
                if (bag.StorageContainerId is not int storageContainerId) continue;

                var content = new PackedContent(InventoryContentType.Container, storageContainerId, bag.StorageContainer?.CurrentParentContainerId, RealContainerAround(bag, bagsById));
                placements.TryAdd((content.ContentType, content.ContentId), content);
            }

            return placements;
        }

        public static bool IsPacked(PackingContainer bag) => bag.ParentPackingContainerId.HasValue && bag.Status == PackingEntryStatus.Packed;

        private static int? RealContainerOf(PackingListEntry entry, Dictionary<int, PackingContainer> bagsById)
            => entry.Status == PackingEntryStatus.Packed && entry.PackingContainerId is int bagId
                ? RealContainerInside(bagsById[bagId], bagsById)
                : null;

        private static int? RealContainerInside(PackingContainer bag, Dictionary<int, PackingContainer> bagsById)
            => bag.StorageContainerId ?? RealContainerAround(bag, bagsById);

        private static int? RealContainerAround(PackingContainer bag, Dictionary<int, PackingContainer> bagsById)
            => IsPacked(bag)
                ? RealContainerInside(bagsById[bag.ParentPackingContainerId!.Value], bagsById)
                : null;
    }
}
