namespace GearInventoryPacking.Core.Exceptions
{
    public class DataPersistenceException(string message, Exception innerException) : Exception(message, innerException)
    {
    }
}
