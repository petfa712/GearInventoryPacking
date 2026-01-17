using GearInventoryPacking.Core.Interfaces.Repos;
using GearInventoryPacking.Core.Interfaces.Services;

namespace GearInventoryPacking.Application
{
    public class DatabaseService(IInventoryRepository inventoryRepository, IPathProvider pathProvider) : IDatabaseService
    {
        private readonly IPathProvider pathProvider = pathProvider;
        private readonly IInventoryRepository repository = inventoryRepository;

        public async Task<Stream> GenerateExportStreamAsync()
        {
            string tempFilePath = await repository.CreateTemporaryBackupAsync();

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

            using (var newFile = File.Create(tempFilePath))
            {
                await fileStream.CopyToAsync(newFile);
            }

            bool isValid = await repository.ValidateDatabaseSchemaAsync(tempFilePath);
            if (!isValid)
            {
                File.Delete(tempFilePath);
                throw new InvalidOperationException("The selected file is not a valid Gear Inventory database.");
            }

            await repository.ReplaceDatabaseFileAsync(tempFilePath);

            File.Delete(tempFilePath);
        }
    }
}
