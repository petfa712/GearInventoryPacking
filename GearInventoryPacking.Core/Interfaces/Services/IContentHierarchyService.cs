using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IContentHierarchyService
    {
        Task<IEnumerable<StorageContentDTO>> DetermineMissingContentAsync(
            IEnumerable<StorageContainer> containers,
            IEnumerable<Item> items,
            Func<HierarchyNode, bool> isPhysicallyMissingPredicate);
    }
}