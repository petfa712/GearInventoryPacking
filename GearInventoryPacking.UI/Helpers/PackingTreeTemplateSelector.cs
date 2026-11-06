using GearInventoryPacking.Presentation.Packing;

namespace GearInventoryPacking.UI.Helpers
{
    public class PackingTreeTemplateSelector : DataTemplateSelector
    {
        public required DataTemplate BagTemplate { get; set; }
        public required DataTemplate EntryTemplate { get; set; }

        protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
        {
            return item is PackingTreeBagRow ? BagTemplate : EntryTemplate;
        }
    }
}
