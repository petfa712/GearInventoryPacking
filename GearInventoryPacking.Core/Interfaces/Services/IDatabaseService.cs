
namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IDatabaseService
    {
        Task<Stream> GenerateExportStreamAsync();
        Task RestoreDatabaseAsync(Stream fileStream);
    }
}
