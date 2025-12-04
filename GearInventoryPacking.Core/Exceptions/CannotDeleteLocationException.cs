namespace GearInventoryPacking.Core.Exceptions
{
    public class CannotDeleteLocationException(string message, Exception innerException) : Exception(message, innerException)
    {
    }
}
