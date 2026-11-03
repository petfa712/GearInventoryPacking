using GearInventoryPacking.Presentation.Components;

namespace GearInventoryPacking.Presentation.Packing
{
    // A named group of rows for a grouped CollectionView - Gather groups by current
    // location, Return groups by default (home) location.
    public class PackingGroup<TRow>(string name, IEnumerable<TRow> items) : BulkObservableCollection<TRow>(items)
    {
        public string Name { get; } = name;
    }
}
