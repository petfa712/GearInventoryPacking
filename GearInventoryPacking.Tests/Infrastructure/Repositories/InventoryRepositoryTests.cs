using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using GearInventoryPacking.Infrastructure;
using GearInventoryPacking.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace GearInventoryPacking.Tests.Infrastructure.Repositories
{
    public class InventoryRepositoryTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly AppDbContext _context;
        private readonly InventoryRepository _repository;

        public InventoryRepositoryTests()
        {
            // 1. Setup SQLite In-Memory Database
            _connection = new SqliteConnection("Filename=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(_connection)
                .Options;

            _context = new AppDbContext(options);
            _context.Database.EnsureCreated();

            // Fix CS7036: Pass a NullLogger since we don't assert logging in these tests
            _repository = new InventoryRepository(_context, NullLogger<InventoryRepository>.Instance);
        }

        public void Dispose()
        {
            _connection.Dispose();
            _context.Dispose();
        }

        [Fact]
        public async Task GetContents_ReturnsVisibleContainer_WhenContainerIsPhysicallyPresent()
        {
            // Arrange
            var attic = new StorageLocation("Attic", "");
            _context.StorageLocations.Add(attic);

            var box = new StorageContainer { Label = "Box A", CurrentStorageLocation = attic, DefaultStorageLocation = attic };
            _context.Containers.Add(box);
            await _context.SaveChangesAsync();

            var expectedContainerLabel = "Box A";

            // Act
            var result = await _repository.GetLocationWithContentsAsync(attic.Id);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.CurrentContainers);
            Assert.Contains(result.CurrentContainers, c => c.Label == expectedContainerLabel);
        }

        [Fact]
        public async Task GetContents_DoesNotReturnItem_WhenItemIsNestedInsidePresentContainer()
        {
            // Arrange
            var attic = new StorageLocation("Attic", "");
            _context.StorageLocations.Add(attic);

            var box = new StorageContainer { Label = "Box A", CurrentStorageLocation = attic, DefaultStorageLocation = attic };
            _context.Containers.Add(box);

            var scarf = new Item { Name = "Scarf", CurrentContainer = box, CurrentStorageLocation = attic, DefaultStorageLocation = attic };
            _context.Items.Add(scarf);
            await _context.SaveChangesAsync();

            var unexpectedItemName = "Scarf";

            // Act
            var result = await _repository.GetLocationWithContentsAsync(attic.Id);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.CurrentItems);
            // The item should NOT be in the top-level list because its container is present
            Assert.DoesNotContain(result.CurrentItems, i => i.Name == unexpectedItemName);
        }

        [Fact]
        public async Task GetContents_ReturnsLooseItem_WhenContainerIsAbsentButItemIsPresent()
        {
            // Arrange: "Orphan" scenario. Item thinks it's in Attic, but its box is in Garage.
            var attic = new StorageLocation("Attic", "");
            var garage = new StorageLocation("Garage", "");
            _context.StorageLocations.AddRange(attic, garage);

            var box = new StorageContainer { Label = "Lost Box", CurrentStorageLocation = garage, DefaultStorageLocation = attic };
            _context.Containers.Add(box);

            // Item logic says it is in the Attic (maybe fell out?), so it has no visible parent in the Attic.
            var item = new Item { Name = "Orphan Item", CurrentContainer = box, CurrentStorageLocation = attic };
            _context.Items.Add(item);
            await _context.SaveChangesAsync();

            var expectedItemName = "Orphan Item";

            // Act
            var result = await _repository.GetLocationWithContentsAsync(attic.Id);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.CurrentItems);

            // Should show up as loose because the parent container is NOT in the result list
            Assert.Contains(result.CurrentItems, i => i.Name == expectedItemName);
        }

        [Fact]
        public async Task GetMissing_ReturnsContainer_WhenContainerIsMissing()
        {
            // Arrange
            var attic = new StorageLocation("Attic", "");
            var garage = new StorageLocation("Garage", "");
            _context.StorageLocations.AddRange(attic, garage);

            var summerBox = new StorageContainer
            {
                Label = "Summer Box",
                DefaultStorageLocation = attic, // Belongs here
                CurrentStorageLocation = garage // Is missing
            };
            _context.Containers.Add(summerBox);
            await _context.SaveChangesAsync();

            var expectedContainerLabel = "Summer Box";

            // Act
            var result = await _repository.GetLocationWithMissingContentAsync(attic.Id);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.DefaultContainers);
            Assert.Contains(result.DefaultContainers, c => c.Label == expectedContainerLabel);
        }

        [Fact]
        public async Task GetMissing_DoesNotReturnItem_WhenParentContainerIsAlsoMissing()
        {
            // Arrange: Shielding Logic. If Box is missing, don't list the items inside it.
            var attic = new StorageLocation("Attic", "");
            var garage = new StorageLocation("Garage", "");
            _context.StorageLocations.AddRange(attic, garage);

            var summerBox = new StorageContainer
            {
                Label = "Summer Box",
                DefaultStorageLocation = attic,
                CurrentStorageLocation = garage
            };
            _context.Containers.Add(summerBox);

            var swimsuit = new Item
            {
                Name = "Swimsuit",
                DefaultStorageLocation = attic,
                CurrentStorageLocation = garage,
                DefaultContainer = summerBox,
                CurrentContainer = summerBox
            };
            _context.Items.Add(swimsuit);
            await _context.SaveChangesAsync();

            var shieldedItemName = "Swimsuit";

            // Act
            var result = await _repository.GetLocationWithMissingContentAsync(attic.Id);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.DefaultItems);
            // Should NOT be in the list (shielded)
            Assert.DoesNotContain(result.DefaultItems, i => i.Name == shieldedItemName);
        }

        [Fact]
        public async Task GetMissing_ReturnsStowawayItem_WhenParentContainerDoesNotBelongToLocation()
        {
            // Arrange: Stowaway Logic. 
            // Passport belongs in Office. It is in Summer Box (which belongs in Attic).
            // Summer Box won't appear on Office Missing List, so Passport MUST appear.
            var office = new StorageLocation("Office", "");
            var attic = new StorageLocation("Attic", "");
            var garage = new StorageLocation("Garage", "");
            _context.StorageLocations.AddRange(office, attic, garage);

            var summerBox = new StorageContainer
            {
                Label = "Summer Box",
                DefaultStorageLocation = attic, // Belongs in Attic
                CurrentStorageLocation = garage
            };
            _context.Containers.Add(summerBox);

            var passport = new Item
            {
                Name = "Passport",
                DefaultStorageLocation = office, // Belongs in Office
                CurrentStorageLocation = garage,
                CurrentContainer = summerBox,
                // The item is missing from Office
            };
            _context.Items.Add(passport);
            await _context.SaveChangesAsync();

            var expectedStowawayItemName = "Passport";

            // Act
            var result = await _repository.GetLocationWithMissingContentAsync(office.Id);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.DefaultItems);

            // Must show up because the container won't represent it in this specific list
            Assert.Contains(result.DefaultItems, i => i.Name == expectedStowawayItemName);
        }
    }
}