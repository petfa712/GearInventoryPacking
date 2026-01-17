using GearInventoryPacking.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Infrastructure
{
    public class DatabaseMigrationService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<DatabaseMigrationService> _logger;

        public DatabaseMigrationService(IServiceScopeFactory scopeFactory, ILogger<DatabaseMigrationService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        public void Initialize()
        {
            try
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                    _logger.LogInformation("Starting Database Migration...");

                    dbContext.Database.Migrate();
                    dbContext.StampDatabaseVersion();

                    //SampleDataSeeder.Seed(dbContext, true);

                    _logger.LogInformation("Database Migration Complete.");
                }
            }
            catch (Exception ex)
            {
                // Log critical error because the app cannot function without the DB
                _logger.LogCritical(ex, "CRITICAL: Database migration failed during startup.");

                // Re-throw the exception so the app crashes visibly.
                throw;
            }
        }
    }
}