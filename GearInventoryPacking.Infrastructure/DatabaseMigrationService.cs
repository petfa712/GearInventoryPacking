using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Infrastructure
{
    public class DatabaseMigrationService(IDbContextFactory<AppDbContext> contextFactory, ILogger<DatabaseMigrationService> logger)
    {
        private readonly IDbContextFactory<AppDbContext> contextFactory = contextFactory;
        private readonly ILogger<DatabaseMigrationService> logger = logger;

        public void Initialize()
        {
            try
            {
                using var dbContext = contextFactory.CreateDbContext();

                logger.LogInformation("Starting Database Migration...");

                dbContext.Database.Migrate();
                dbContext.StampDatabaseVersion();

                logger.LogInformation("Database Migration Complete.");
            }
            catch (Exception ex)
            {
                // Log critical error because the app cannot function without the DB
                logger.LogCritical(ex, "CRITICAL: Database migration failed during startup.");

                // Re-throw the exception so the app crashes visibly.
                throw;
            }
        }
    }
}