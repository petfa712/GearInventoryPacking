namespace GearInventoryPacking.Core.Interfaces.Services
{
    public interface IDatabaseMaintenanceService
    {
        Task<string> CreateTemporaryBackupAsync();

        Task<bool> ValidateDatabaseSchemaAsync(string filePath);

        Task ReplaceDatabaseFileAsync(string sourcePath);
    }
}
