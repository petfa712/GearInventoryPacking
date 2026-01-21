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

                    FixTagColors(dbContext);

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

        private static void FixTagColors(AppDbContext dbContext)
        {
            var allTags = dbContext.Tags.ToList();
            bool hasChanges = false;

            foreach (var tag in allTags)
            {
                // Generate what the color SHOULD be
                var expectedColor = Generate(tag.Name);

                // If the current color is different, update it
                if (tag.ColorHex != expectedColor)
                {
                    tag.ColorHex = expectedColor;
                    hasChanges = true;
                }
            }

            if (hasChanges)
            {
                dbContext.SaveChanges();
            }
        }

        private static readonly string[] Palette =
[
            "#FF7F11", // Orange
            "#FFD200", // Yellow (Bright! Needs Black text)
            "#0F992F", // Green #098205
            "#0BA2B3", // Cyan/Turquoise
            "##2948ff", // Blue
            "#C22CE6", // Purple
            "#F33D73", // Pink   ##c9247c, #de2626
                ];

        public static string Generate(string tagName)
        {
            if (string.IsNullOrWhiteSpace(tagName)) return "#512BD4";

            int hash = tagName.Trim().ToLower().GetHashCode();
            int index = Math.Abs(hash) % Palette.Length;
            return Palette[index];
        }
    }
}