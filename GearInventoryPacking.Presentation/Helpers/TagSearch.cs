using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Helpers;

namespace GearInventoryPacking.Presentation.Helpers
{
    public static class TagSearch
    {
        public static IEnumerable<TagDTO> Alphabetically(IEnumerable<TagDTO> tags)
            => tags.OrderBy(tag => tag.Name, new NaturalStringComparer());

        public static IEnumerable<TagDTO> Matching(IEnumerable<TagDTO> tags, string searchText)
            => Alphabetically(tags.Where(tag => tag.Name.Contains(searchText.Trim(), StringComparison.OrdinalIgnoreCase)));
    }
}
