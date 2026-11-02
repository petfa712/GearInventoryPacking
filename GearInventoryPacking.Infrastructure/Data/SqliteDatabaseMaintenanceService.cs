using GearInventoryPacking.Core.Interfaces.Services;
using GearInventoryPacking.Infrastructure;
using Microsoft.Data.Sqlite;

namespace GearInventoryPacking.Infrastructure.Data
{
    public class SqliteDatabaseMaintenanceService(IPathProvider pathProvider) : IDatabaseMaintenanceService
    {
        public async Task<string> CreateTemporaryBackupAsync()
        {
            string tempPath = pathProvider.GetTemporaryCachePath("export_temp.db");

            if (File.Exists(tempPath)) File.Delete(tempPath);

            using (var sourceConnection = new SqliteConnection($"Data Source={pathProvider.GetDatabasePath()}"))
            using (var destinationConnection = new SqliteConnection($"Data Source={tempPath}"))
            {
                await sourceConnection.OpenAsync();
                await destinationConnection.OpenAsync();

                sourceConnection.BackupDatabase(destinationConnection);
            }

            SqliteConnection.ClearPool(new SqliteConnection($"Data Source={tempPath}"));

            return tempPath;
        }

        public async Task<bool> ValidateDatabaseSchemaAsync(string filePath)
        {
            try
            {
                using var connection = new SqliteConnection($"Data Source={filePath}");
                await connection.OpenAsync();

                var integrityCmd = connection.CreateCommand();
                integrityCmd.CommandText = "PRAGMA integrity_check;";
                if ((await integrityCmd.ExecuteScalarAsync())?.ToString()?.ToLower() != "ok") return false;

                var versionCmd = connection.CreateCommand();
                versionCmd.CommandText = "PRAGMA user_version;";
                var version = Convert.ToInt32(await versionCmd.ExecuteScalarAsync());

                // Older backups are accepted and upgraded on the next migration;
                // backups from a newer app version are refused.
                return version >= AppDbContext.MinimumSupportedSchemaVersion
                    && version <= AppDbContext.CurrentSchemaVersion;
            }
            catch { return false; }
        }

        public Task ReplaceDatabaseFileAsync(string sourcePath)
        {
            SqliteConnection.ClearAllPools();
            File.Copy(sourcePath, pathProvider.GetDatabasePath(), overwrite: true);
            return Task.CompletedTask;
        }
    }
}
