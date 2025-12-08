using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;

namespace GearInventoryPacking.Application.DTOFactories
{
    public static class StorageContentFactory
    {
        public static StorageContentDTO Create(StorageContainer container)
        {
            if (container == null) throw new ArgumentNullException(nameof(container));

            int count = container.CurrentItems?.Count ?? 0;
            count += container.CurrentChildContainers?.Count ?? 0;

            var subtitle = container.Description ?? string.Empty;

            return new StorageContentDTO
            {
                Id = container.Id,
                Name = container.Label ?? "Unnamed Container",
                Subtitle = subtitle,
                IconDisplay = "📦",
                IsContainer = true,
                Count = count
            };
        }

        public static StorageContentDTO Create(Item item)
        {
            ArgumentNullException.ThrowIfNull(item);

            // Logic: Prioritize Description, fallback to Weight if available
            string subtitle = !string.IsNullOrWhiteSpace(item.Description)
                ? item.Description
                : item.WeightGrams > 0 ? $"{item.WeightGrams}g" : "No description";

            int count = (int)(item.Amount ?? 1);

            return new StorageContentDTO
            {
                Id = item.Id,
                Name = item.Name ?? "Unnamed Item",
                Subtitle = subtitle,
                IconDisplay = "🛠️",
                IsContainer = false,
                Count = count
            };
        }

        public static IEnumerable<StorageContentDTO> CreateList(IEnumerable<StorageContainer> containers)
        {
            if (containers == null) return new List<StorageContentDTO>();
            return containers.Select(Create).ToList();
        }

        public static IEnumerable<StorageContentDTO> CreateList(IEnumerable<Item> items)
        {
            if (items == null) return new List<StorageContentDTO>();
            return items.Select(Create).ToList();
        }

        public static IEnumerable<StorageContentDTO> CreateCombinedList(
            IEnumerable<StorageContainer> containers,
            IEnumerable<Item> items)
        {
            var result = new List<StorageContentDTO>();

            if (containers != null)
            {
                result.AddRange(CreateList(containers));
            }

            if (items != null)
            {
                result.AddRange(CreateList(items));
            }

            return result;
        }
    }
}