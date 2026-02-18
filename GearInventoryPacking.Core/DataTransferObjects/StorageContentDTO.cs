using GearInventoryPacking.Core.Domain.Enums;
using System.Collections.ObjectModel;

namespace GearInventoryPacking.Core.DataTransferObjects
{
    public class StorageContentDTO
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string CurrentPath { get; set; } = string.Empty;
        public string DefaultPath { get; set; } = string.Empty;
        public string RawDefaultPath { get; set; } = string.Empty;
        public string IconDisplay { get; set; } = "❓"; // Default icon
        public int? DefaultLocationId {  get; set; }
        public int? DefaultContainerId { get; set; }
        public int? CurrentLocationId { get; set; }
        public int? CurrentContainerId { get; set; }
        public string CurrentLocationName { get; set; } = string.Empty;
        public InventoryContentType ContentType { get; set; }

        public ObservableCollection<TagDTO> Tags { get; set; } = [];

        public bool IsMisplaced => ((DefaultContainerId.HasValue || CurrentContainerId.HasValue) && DefaultContainerId != CurrentContainerId) ||
            (DefaultContainerId == null && CurrentContainerId == null && DefaultLocationId != CurrentLocationId);
    }
}