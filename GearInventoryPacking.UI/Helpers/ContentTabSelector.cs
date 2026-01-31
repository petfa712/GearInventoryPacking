using GearInventoryPacking.Core.DataTransferObjects;

namespace GearInventoryPacking.UI.Helpers
{
    public class ContentTabSelector : DataTemplateSelector
    {
        public required DataTemplate MisplacedTemplate { get; set; }
        public required DataTemplate NormalTemplate { get; set; }

        protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
        {
            if (item is StorageContentDTO dto)
            {
                return dto.IsMisplaced ? MisplacedTemplate : NormalTemplate;
            }
            return NormalTemplate;
        }
    }
}
