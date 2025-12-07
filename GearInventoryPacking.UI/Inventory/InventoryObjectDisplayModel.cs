namespace GearInventoryPacking.UI.Inventory
{
    // This is a helper class just for the UI List
    public class InventoryObjectDisplayModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Subtitle { get; set; }
        public string IconDisplay { get; set; } // e.g. "📦" or "🎿"
        public bool IsContainer { get; set; }
    }
}