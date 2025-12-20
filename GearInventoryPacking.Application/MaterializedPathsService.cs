using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Core.Interfaces;
using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Application
{
    public class MaterializedPathsService : IMaterializedPathsService
    {
        private readonly IInventoryRepository repository;
        private readonly ILogger<MaterializedPathsService> logger;

        public MaterializedPathsService(IInventoryRepository repository, ILogger<MaterializedPathsService> logger)
        {
            this.repository = repository;
            this.logger = logger;
        }

        public async Task<string> GetReadablePathAsync(int? locationId, string? pathString, int entityId)
        {
            var breadcrumbs = new List<string>();

            var locationName = await GetLocationNameAsync(locationId).ConfigureAwait(false);
            breadcrumbs.Add(locationName);

            if (!string.IsNullOrEmpty(pathString))
            {
                var parentNames = await GetOrderedContainerNamesAsync(pathString, entityId).ConfigureAwait(false);
                breadcrumbs.AddRange(parentNames);
            }

            return string.Join(" › ", breadcrumbs);
        }

        private async Task<string> GetLocationNameAsync(int? locationId)
        {
            if (!locationId.HasValue) return "Unknown Location";

            var location = await repository.GetStorageLocationLightByIdAsync(locationId.Value).ConfigureAwait(false);
            return location?.Name ?? "Unknown Location";
        }

        private async Task<List<string>> GetOrderedContainerNamesAsync(string pathString, int entityId)
        {
            var ids = ParsePathToIds(pathString)
                        .Where(id => id != entityId)
                        .ToList();

            if (!ids.Any()) return new List<string>();

            var containers = await repository.GetContainersByIdsAsync(ids).ConfigureAwait(false);

            return ids
                .Select(id => containers.FirstOrDefault(c => c.Id == id)?.Name)
                .Where(name => !string.IsNullOrEmpty(name))
                .Cast<string>()
                .ToList();
        }

        private List<int> ParsePathToIds(string pathString)
        {
            if (string.IsNullOrEmpty(pathString)) return new List<int>();

            return pathString
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s, out var id) ? id : (int?)null)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .ToList();
        }
    }
}