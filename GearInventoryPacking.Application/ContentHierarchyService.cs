using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.Application
{
    public class ContentHierarchyService(IMaterializedPathsService materializedPathsService) : IContentHierarchyService
    {
        private readonly IMaterializedPathsService pathsService = materializedPathsService;

        public async Task<IEnumerable<StorageContentDTO>> DetermineMissingContentAsync(
            IEnumerable<StorageContainer> containers,
            IEnumerable<Item> items,
            Func<HierarchyNode, bool> isPhysicallyMissingPredicate)
        {
            var sortedNodes = CreateSortedHierarchy(containers, items);

            return await FindMissingContentWithPruning(sortedNodes, isPhysicallyMissingPredicate);
        }

#pragma warning disable CA1822 // Mark members as static
        private List<HierarchyNode> CreateSortedHierarchy(IEnumerable<StorageContainer> containers, IEnumerable<Item> items)
        {
            var nodes = new List<HierarchyNode>();

            nodes.AddRange(containers.Select(c => new HierarchyNode(c)));
            nodes.AddRange(items.Select(i => new HierarchyNode(i)));

            return [.. nodes.OrderBy(x => x.DefaultPath?.Length ?? 0)];
        }

        private async Task<List<StorageContentDTO>> FindMissingContentWithPruning(
            List<HierarchyNode> nodes,
            Func<HierarchyNode, bool> isPhysicallyMissingPredicate)
        {
            var missingContent = new List<StorageContentDTO>();
            var missingContainerIds = new HashSet<int>();

            foreach (var node in nodes)
            {
                bool isParentMissing = IsParentKnownMissing(node, missingContainerIds);

                bool isWithIntendedParent = node.DefaultParentId.HasValue &&
                                    node.CurrentParentId == node.DefaultParentId;

                if (isParentMissing && isWithIntendedParent)
                {
                    if (node.IsContainer) missingContainerIds.Add(node.Id);
                    continue;
                }

                if (isPhysicallyMissingPredicate(node))
                {
                    missingContent.Add(await ConvertNodeToDto(node));

                    if (node.IsContainer) missingContainerIds.Add(node.Id);
                }
            }

            return missingContent;
        }

        private bool IsParentKnownMissing(HierarchyNode node, HashSet<int> missingContainerIds)
        {
            return node.DefaultParentId.HasValue && missingContainerIds.Contains(node.DefaultParentId.Value);
        }

        private async Task<StorageContentDTO> ConvertNodeToDto(HierarchyNode node)
        {
            var locationPath = await pathsService.GetReadablePathAsync(node.CurrentLocationId, node.CurrentPath, node.Id);

            return node.IsContainer
                ? StorageContentFactory.Create((StorageContainer)node.Entity, locationPath)
                : StorageContentFactory.Create((Item)node.Entity, locationPath);
        }
    }
}