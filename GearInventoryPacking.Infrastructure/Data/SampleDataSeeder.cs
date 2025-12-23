using GearInventoryPacking.Core.Domain.Enums; // Updated Namespace
using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using Microsoft.EntityFrameworkCore;

namespace GearInventoryPacking.Infrastructure.Data
{
    public static class SampleDataSeeder
    {
        public static void Seed(AppDbContext context, bool reset)
        {
            if (reset)
            {
                context.Database.EnsureDeleted();
                context.Database.Migrate();
            }

            if (context.StorageLocations.Any()) return;

            // =============================================================
            // 2. LOCATIONS
            // =============================================================
            var garage = new StorageLocation("Garage", "Main storage, tools, and workbench.");
            var attic = new StorageLocation("Attic", "Long-term seasonal storage.");
            var office = new StorageLocation("Home Office", "Electronics and desk.");
            var car = new StorageLocation("Car Trunk", "Mobile storage.");
            var basement = new StorageLocation("Basement", "Utility room and pantry.");

            var locations = new List<StorageLocation> { garage, attic, office, car, basement };
            context.StorageLocations.AddRange(locations);
            context.SaveChanges();

            // =============================================================
            // 3. CONTAINERS
            // =============================================================

            var winterBox = new StorageContainer
            {
                Name = "Winter Clothes Box",
                Description = "Coats and scarves",
                ContainerSize = ObjectSize.ExtraLarge, // Updated Enum
                DefaultStorageLocationId = attic.Id,
                CurrentStorageLocationId = attic.Id
            };

            var summerBox = new StorageContainer
            {
                Name = "Summer Clothes Box",
                Description = "Shorts and swimwear",
                ContainerSize = ObjectSize.Large, // Updated Enum
                DefaultStorageLocationId = attic.Id,
                CurrentStorageLocationId = garage.Id
            };

            var toolChest = new StorageContainer
            {
                Name = "Red Tool Chest",
                Description = "Heavy duty tools",
                ContainerSize = ObjectSize.ExtraLarge, // Updated Enum
                DefaultStorageLocationId = garage.Id,
                CurrentStorageLocationId = garage.Id
            };

            var travelBag = new StorageContainer
            {
                Name = "Travel Backpack",
                Description = "Osprey 40L",
                ContainerSize = ObjectSize.Medium, // Updated Enum
                DefaultStorageLocationId = basement.Id,
                CurrentStorageLocationId = basement.Id
            };

            var parentlessContainer = new StorageContainer
            {
                Name = "Container without parent",
                Description = "This container is not located in a locaiton.",
                ContainerSize = ObjectSize.Medium,
                DefaultStorageLocationId = null,
                CurrentStorageLocationId = null
            };

            context.Containers.AddRange(winterBox, summerBox, toolChest, travelBag, parentlessContainer);
            context.SaveChanges();

            // --- Nested Containers ---

            var toolDrawer = new StorageContainer
            {
                Name = "Top Drawer (Misc)",
                Description = "Small loose items",
                ContainerSize = ObjectSize.Small, // Updated Enum
                DefaultStorageLocationId = garage.Id,
                CurrentStorageLocationId = garage.Id,
                DefaultParentContainerId = toolChest.Id,
                CurrentParentContainerId = toolChest.Id
            };

            var toiletryKit = new StorageContainer
            {
                Name = "Toiletry Kit",
                Description = "Toothbrush, soap",
                ContainerSize = ObjectSize.Small, // Updated Enum
                DefaultStorageLocationId = basement.Id,
                CurrentStorageLocationId = basement.Id,
                DefaultParentContainerId = travelBag.Id,
                CurrentParentContainerId = travelBag.Id
            };

            context.Containers.AddRange(toolDrawer, toiletryKit);
            context.SaveChanges();

            // =============================================================
            // 4. ITEMS
            // =============================================================

            var items = new List<Item>();

            // 1. Happy Path
            items.Add(new Item
            {
                Name = "Winter Parka",
                DefaultContainerId = winterBox.Id,
                CurrentContainerId = winterBox.Id,
                DefaultStorageLocationId = attic.Id,
                CurrentStorageLocationId = attic.Id
            });

            // 2. Nested Item
            items.Add(new Item
            {
                Name = "Precision Screwdriver",
                DefaultContainerId = toolDrawer.Id,
                CurrentContainerId = toolDrawer.Id,
                DefaultStorageLocationId = garage.Id,
                CurrentStorageLocationId = garage.Id
            });

            // 3. Shielded Item (Wrong Room via Box)
            items.Add(new Item
            {
                Name = "Speedo Swimsuit",
                DefaultContainerId = summerBox.Id,
                CurrentContainerId = summerBox.Id,
                DefaultStorageLocationId = attic.Id,
                CurrentStorageLocationId = garage.Id
            });

            // 4. Loose Missing Item
            items.Add(new Item
            {
                Name = "Cordless Drill",
                DefaultContainerId = toolChest.Id,
                CurrentContainerId = null,
                DefaultStorageLocationId = garage.Id,
                CurrentStorageLocationId = office.Id
            });

            // 5. Limbo Item
            items.Add(new Item
            {
                Name = "Mystery Gadget (Unsorted)",
                DefaultContainerId = null,
                CurrentContainerId = null,
                DefaultStorageLocationId = null,
                CurrentStorageLocationId = null
            });

            // 6. Deep Missing
            items.Add(new Item
            {
                Name = "Toothbrush",
                DefaultContainerId = toiletryKit.Id,
                CurrentContainerId = null,
                DefaultStorageLocationId = basement.Id,
                CurrentStorageLocationId = car.Id
            });

            context.Items.AddRange(items);
            context.SaveChanges();

            // =============================================================
            // 5. GENERATE PATHS
            // =============================================================
            GenerateAllPaths(context);
        }

        private static void GenerateAllPaths(AppDbContext context)
        {
            var containers = context.Containers.ToList();
            var items = context.Items.ToList();

            foreach (var container in containers)
            {
                container.CurrentPath = BuildPath(context, container.Id, container.CurrentParentContainerId, isDefault: false);
                container.DefaultPath = BuildPath(context, container.Id, container.DefaultParentContainerId, isDefault: true);
            }

            foreach (var item in items)
            {
                item.CurrentPath = BuildPath(context, item.Id, item.CurrentContainerId, isDefault: false);
                item.DefaultPath = BuildPath(context, item.Id, item.DefaultContainerId, isDefault: true);
            }

            context.SaveChanges();
        }

        private static string BuildPath(AppDbContext context, int entityId, int? parentId, bool isDefault)
        {
            if (parentId == null) return $"/{entityId}/";

            var parent = context.Containers.Find(parentId);
            if (parent == null) return $"/{entityId}/";

            string parentPath = BuildPath(context, parent.Id, isDefault ? parent.DefaultParentContainerId : parent.CurrentParentContainerId, isDefault);

            return $"{parentPath}{entityId}/";
        }
    }
}