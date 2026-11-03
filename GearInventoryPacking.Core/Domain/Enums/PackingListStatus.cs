namespace GearInventoryPacking.Core.Domain.Enums
{
    public enum PackingListStatus
    {
        Unknown,

        Template = 1,

        Draft = 2,

        Gathering = 3,

        Packing = 4,

        Returning = 5,

        Completed = 6,
    }
}
