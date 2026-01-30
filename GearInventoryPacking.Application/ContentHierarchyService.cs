using GearInventoryPacking.Application.DTOFactories;
using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;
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

            var missingContent = new List<StorageContentDTO>();

            var missingNodes = FindMissingNodesWithPruning(sortedNodes, isPhysicallyMissingPredicate);

            var (locationLookup, containerLookup) = await FetchPathNamesLookupsAsync(missingNodes);

            return MapNodesToDtos(missingNodes, locationLookup, containerLookup);
        }

        public async Task AddPathsToMisplacedContentAsync(IEnumerable<StorageContentDTO> dtos)
        {
            var misplaced = dtos.Where(d => d.IsMisplaced).ToList();
            if (misplaced.Count == 0) return;

            var locationIds = misplaced.Where(m => m.DefaultLocationId.HasValue)
                                       .Select(m => m.DefaultLocationId!.Value).Distinct();

            var containerIds = misplaced.SelectMany(m => pathsService.GetIdsFromPathString(m.RawDefaultPath ?? ""))
                                        .Distinct();

            var (locationLookup, containerLookup) = await FetchPathNamesLookupsInternalAsync(locationIds, containerIds);

            foreach (var dto in misplaced)
            {
                string? locationName = null;
                if (dto.DefaultLocationId.HasValue)
                {
                    locationLookup.TryGetValue(dto.DefaultLocationId.Value, out locationName);
                }

                int? containerSelfId = dto.ContentType == InventoryContentType.Container ? dto.Id : null;
                dto.DefaultPath = pathsService.BuildReadablePath(dto.RawDefaultPath, dto.DefaultLocationId, locationName, containerLookup, excludeId: containerSelfId);
            }
        }


#pragma warning disable CA1822 // Mark members as static
        private List<HierarchyNode> CreateSortedHierarchy(IEnumerable<StorageContainer> containers, IEnumerable<Item> items)
        {
            var nodes = new List<HierarchyNode>();

            nodes.AddRange(containers.Select(c => new HierarchyNode(c)));
            nodes.AddRange(items.Select(i => new HierarchyNode(i)));

            return [.. nodes.OrderBy(x => x.DefaultPath?.Length ?? 0)];
        }

        private List<HierarchyNode> FindMissingNodesWithPruning(
            List<HierarchyNode> nodes,
            Func<HierarchyNode, bool> isPhysicallyMissingPredicate)
        {
            var missingNodes = new List<HierarchyNode>();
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
                    missingNodes.Add(node);

                    if (node.IsContainer) missingContainerIds.Add(node.Id);
                }
            }

            return missingNodes;
        }

        private bool IsParentKnownMissing(HierarchyNode node, HashSet<int> missingContainerIds)
        {
            return node.DefaultParentId.HasValue && missingContainerIds.Contains(node.DefaultParentId.Value);
        }

        private async Task<(Dictionary<int, string> Locations, Dictionary<int, string> Containers)> FetchPathNamesLookupsAsync(
            List<HierarchyNode> nodes)
        {
            var locationIds = nodes.Select(n => n.CurrentLocationId)
                .Concat(nodes.Select(n => n.DefaultLocationId))
                .Where(id => id.HasValue)
                .Cast<int>()
                .Distinct();

            var containerIds = nodes.SelectMany(n => new[] { n.CurrentPath, n.DefaultPath })
                .Where(path => path != null)
                .SelectMany(path => pathsService.GetIdsFromPathString(path!))
                .Distinct();

            return await FetchPathNamesLookupsInternalAsync(locationIds, containerIds);
        }

        private async Task<(Dictionary<int, string> Locations, Dictionary<int, string> Containers)> FetchPathNamesLookupsInternalAsync(
            IEnumerable<int> locationIds,
            IEnumerable<int> containerIds)
        {
            var locationTask = pathsService.GetLocationNamesLookupAsync(locationIds);
            var containerTask = pathsService.GetContainerNamesLookupAsync(containerIds);

            await Task.WhenAll(locationTask, containerTask);

            return (await locationTask, await containerTask);
        }

        private List<StorageContentDTO> MapNodesToDtos(
            List<HierarchyNode> nodes,
            Dictionary<int, string> locationLookup,
            Dictionary<int, string> containerLookup)
        {
            return nodes.Select(node => CreateMissingContentDto(node, locationLookup, containerLookup)).ToList();
        }

        private StorageContentDTO CreateMissingContentDto(
            HierarchyNode node,
            Dictionary<int, string> locationLookup,
            Dictionary<int, string> containerLookup)
        {
            int? containerSelfId = node.Entity is StorageContainer ? node.Id : null;
            var currentPath = ResolveReadablePath(node.CurrentPath, node.CurrentLocationId, locationLookup, containerLookup, containerSelfId);
            var defaultPath = ResolveReadablePath(node.DefaultPath, node.DefaultLocationId, locationLookup, containerLookup, containerSelfId);

            var storageContentDto = node.IsContainer
                ? StorageContentFactory.Create((StorageContainer)node.Entity, currentPath, defaultPath)
                : StorageContentFactory.Create((Item)node.Entity, currentPath);

            storageContentDto.CurrentPath = currentPath;
            storageContentDto.DefaultPath = defaultPath;

            return storageContentDto;
        }

        private string ResolveReadablePath(
            string? rawPath,
            int? locationId,
            Dictionary<int, string> locationLookup,
            Dictionary<int, string> containerLookup,
            int? excludeId)
        {
            string? locationName = null;
            if (locationId.HasValue)
            {
                locationLookup.TryGetValue(locationId.Value, out locationName);
            }

            return pathsService.BuildReadablePath(rawPath, locationId, locationName, containerLookup, excludeId);
        }
    }
}