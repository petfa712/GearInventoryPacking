namespace GearInventoryPacking.UI.Helpers
{
    [ContentProperty(nameof(EnumType))]
    public class EnumCollectionExtension : IMarkupExtension
    {
        public Type? EnumType { get; set; }

        public object? ProvideValue(IServiceProvider serviceProvider)
        {
            if (EnumType == null) return null;

            return Enum.GetValues(EnumType)
                       .Cast<Enum>()
                       .Where(e => Convert.ToInt32(e) != 0)
                       .ToList();
        }
    }
}