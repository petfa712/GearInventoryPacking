namespace GearInventoryPacking.Presentation.Packing
{
    // A packing-only entry added directly in step 1 (e.g. snacks) - never tracked in
    // inventory, so there's no Item behind it, just a name and a quantity.
    public class PackingOnlyRow(string displayName, int quantity)
    {
        public string DisplayName { get; } = displayName;
        public int Quantity { get; } = quantity;
    }
}
