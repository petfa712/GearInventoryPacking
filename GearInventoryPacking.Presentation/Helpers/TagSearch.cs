using GearInventoryPacking.Core.DataTransferObjects;

namespace GearInventoryPacking.Presentation.Helpers
{
    public static class TagSearch
    {
        public static IEnumerable<TagDTO> Alphabetically(IEnumerable<TagDTO> tags)
            => tags.OrderBy(tag => tag.Name, StringComparer.CurrentCultureIgnoreCase);

        public static IEnumerable<TagDTO> Matching(IEnumerable<TagDTO> tags, string searchText)
            => Alphabetically(tags.Where(tag => tag.Name.Contains(searchText.Trim(), StringComparison.OrdinalIgnoreCase)));
    }
}
