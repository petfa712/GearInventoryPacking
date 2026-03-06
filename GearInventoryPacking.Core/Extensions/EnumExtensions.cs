using System.ComponentModel;
using System.Reflection;

namespace GearInventoryPacking.Core.Extensions
{
    public static class EnumExtensions
    {
        public static string GetDescription(this Enum value)
        {
            FieldInfo? field = value.GetType().GetField(value.ToString());

            return field == null ||
                Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute)) is not DescriptionAttribute attribute ?
                    value.ToString() :
                    attribute.Description;
        }
    }
}