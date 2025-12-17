using System.ComponentModel;

namespace GearInventoryPacking.Core.Domain.Enums
{
    public enum ObjectSize
    {
        [Description("Unknown")]
        None = 0,

        [Description("Small")]
        Small = 1,

        [Description("Medium")]
        Medium = 2,

        [Description("Large")]
        Large = 3,

        [Description("Extra Large")]
        ExtraLarge = 4
    }
}