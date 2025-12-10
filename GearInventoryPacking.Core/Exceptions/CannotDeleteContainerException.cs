namespace GearInventoryPacking.Core.Exceptions
{
    public class CannotDeleteContainerException(string message, Exception innerException) : Exception(message, innerException)
    {
    }
}
