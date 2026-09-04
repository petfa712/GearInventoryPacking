using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.Application
{
    public class DatabaseService(IDatabaseMaintenanceService maintenance, IPathProvider pathProvider) : IDatabaseService
    {
        public async Task<Stream> GenerateExportStreamAsync()
        {
            string tempFilePath = await maintenance.CreateTemporaryBackupAsync();

            return new FileStream(tempFilePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite,
                4096,
                FileOptions.DeleteOnClose);
        }

        public async Task RestoreDatabaseAsync(Stream fileStream)
        {
            string tempFilePath = pathProvider.GetTemporaryCachePath("import_check.db");

            try
            {
                using (var newFile = File.Create(tempFilePath))
                {
                    await fileStream.CopyToAsync(newFile);
                }

                bool isValid = await maintenance.ValidateDatabaseSchemaAsync(tempFilePath);
                if (!isValid)
                {
                    throw new InvalidOperationException("The selected file is not a valid Gear Inventory database.");
                }

                await maintenance.ReplaceDatabaseFileAsync(tempFilePath);
            }
            finally
            {
                if (File.Exists(tempFilePath)) File.Delete(tempFilePath);
            }
        }
    }
}
