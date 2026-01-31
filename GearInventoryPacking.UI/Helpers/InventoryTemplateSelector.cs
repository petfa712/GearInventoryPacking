using GearInventoryPacking.Core.DataTransferObjects;
using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.UI.Helpers
{
    public class InventoryTemplateSelector : DataTemplateSelector
    {
        public required DataTemplate LocationTemplate { get; set; }
        public required DataTemplate DefaultTemplate { get; set; }

        protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
        {
            return ((StorageContentDTO)item).ContentType == InventoryContentType.Location
                ? LocationTemplate
                : DefaultTemplate;
        }
    }
}
