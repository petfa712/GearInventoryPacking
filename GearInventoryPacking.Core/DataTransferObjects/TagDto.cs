namespace GearInventoryPacking.Core.DataTransferObjects
{
    public class TagDTO
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string ColorHex { get; set; }

        public string TextColorHex { get; set; } = "#FFFFFF";
    }

}
