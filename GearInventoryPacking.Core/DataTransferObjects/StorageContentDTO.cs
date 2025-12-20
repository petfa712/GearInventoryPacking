using GearInventoryPacking.Core.Domain.Enums;

namespace GearInventoryPacking.Core.DataTransferObjects
{
    public class StorageContentDTO
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string LocationPath { get; set; } = string.Empty;
        public string IconDisplay { get; set; } = "❓"; // Default icon
        public int? DefaultLocation {  get; set; }
        public int? DefaultContainer { get; set; }

        public InventoryContentType ContentType { get; set; }
    }
}