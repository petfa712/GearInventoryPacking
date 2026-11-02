namespace GearInventoryPacking.Core.Exceptions
{
    public class UniqueConstraintViolationException(string message, Exception innerException) : DataPersistenceException(message, innerException)
    {
    }
}
