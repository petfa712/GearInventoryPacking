using GearInventoryPacking.Core.DataTransferObjects;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.UI.Helpers
{
    public partial class StorageContentGroup(string name, IEnumerable<StorageContentDTO> items) : BulkObservableCollection<StorageContentDTO>(items)
    {
        public string Name { get; private set; } = name;
    }
}
