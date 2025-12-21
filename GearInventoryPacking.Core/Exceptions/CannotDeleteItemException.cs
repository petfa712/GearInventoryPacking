namespace GearInventoryPacking.Core.Exceptions
{
    public class CannotDeleteItemException(string message, Exception innerException) : Exception(message, innerException)
    {
    }
}
