using GearInventoryPacking.Core.Domain.Enums;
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
            // 1. TAGS (Global)
            // =============================================================
            var tagWinter = new Tag { Name = "Winter", ColorHex = "#2196F3" }; // Blue
            var tagSummer = new Tag { Name = "Summer", ColorHex = "#FF9800" }; // Orange
            var tagCamping = new Tag { Name = "Camping", ColorHex = "#4CAF50" }; // Green
            var tagTravel = new Tag { Name = "Travel", ColorHex = "#9C27B0" }; // Purple
            var tagTools = new Tag { Name = "Tools", ColorHex = "#607D8B" }; // Grey Blue
            var tagSwimming = new Tag { Name = "Swimming", ColorHex = "#00BCD4" }; // Cyan
            var tagValuable = new Tag { Name = "Valuable", ColorHex = "#F44336" }; // Red

            var tags = new List<Tag> { tagWinter, tagSummer, tagCamping, tagTravel, tagTools, tagSwimming, tagValuable };
            context.Tags.AddRange(tags);
            context.SaveChanges(); // Save to get IDs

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
                ContainerSize = ObjectSize.ExtraLarge,
                DefaultStorageLocationId = attic.Id,
                CurrentStorageLocationId = attic.Id
            };
            // Link Tags
            winterBox.ContainerTags.Add(new ContainerTag { Tag = tagWinter });

            var summerBox = new StorageContainer
            {
                Name = "Summer Clothes Box",
                Description = "Shorts and swimwear",
                ContainerSize = ObjectSize.Large,
                DefaultStorageLocationId = attic.Id,
                CurrentStorageLocationId = garage.Id
            };
            summerBox.ContainerTags.Add(new ContainerTag { Tag = tagSummer });
            summerBox.ContainerTags.Add(new ContainerTag { Tag = tagSwimming });

            var toolChest = new StorageContainer
            {
                Name = "Red Tool Chest",
                Description = "Heavy duty tools",
                ContainerSize = ObjectSize.ExtraLarge,
                DefaultStorageLocationId = garage.Id,
                CurrentStorageLocationId = garage.Id
            };
            toolChest.ContainerTags.Add(new ContainerTag { Tag = tagTools });

            var travelBag = new StorageContainer
            {
                Name = "Travel Backpack",
                Description = "Osprey 40L",
                ContainerSize = ObjectSize.Medium,
                DefaultStorageLocationId = basement.Id,
                CurrentStorageLocationId = basement.Id
            };
            travelBag.ContainerTags.Add(new ContainerTag { Tag = tagTravel });
            travelBag.ContainerTags.Add(new ContainerTag { Tag = tagCamping });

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
                ContainerSize = ObjectSize.Small,
                DefaultStorageLocationId = garage.Id,
                CurrentStorageLocationId = garage.Id,
                DefaultParentContainerId = toolChest.Id,
                CurrentParentContainerId = toolChest.Id
            };
            toolDrawer.ContainerTags.Add(new ContainerTag { Tag = tagTools });

            var toiletryKit = new StorageContainer
            {
                Name = "Toiletry Kit",
                Description = "Toothbrush, soap",
                ContainerSize = ObjectSize.Small,
                DefaultStorageLocationId = basement.Id,
                CurrentStorageLocationId = basement.Id,
                DefaultParentContainerId = travelBag.Id,
                CurrentParentContainerId = travelBag.Id
            };
            toiletryKit.ContainerTags.Add(new ContainerTag { Tag = tagTravel });

            context.Containers.AddRange(toolDrawer, toiletryKit);
            context.SaveChanges();

            // =============================================================
            // 4. ITEMS
            // =============================================================

            var items = new List<Item>();

            // 1. Happy Path
            var parka = new Item
            {
                Name = "Winter Parka",
                DefaultContainerId = winterBox.Id,
                CurrentContainerId = winterBox.Id,
                DefaultStorageLocationId = attic.Id,
                CurrentStorageLocationId = attic.Id
            };
            parka.ItemTags.Add(new ItemTag { Tag = tagWinter });
            items.Add(parka);

            // 2. Nested Item
            var screwdriver = new Item
            {
                Name = "Precision Screwdriver",
                DefaultContainerId = toolDrawer.Id,
                CurrentContainerId = toolDrawer.Id,
                DefaultStorageLocationId = garage.Id,
                CurrentStorageLocationId = garage.Id
            };
            screwdriver.ItemTags.Add(new ItemTag { Tag = tagTools });
            items.Add(screwdriver);

            // 3. Shielded Item (Wrong Room via Box)
            var swimSuit = new Item
            {
                Name = "Speedo Swimsuit",
                DefaultContainerId = summerBox.Id,
                CurrentContainerId = summerBox.Id,
                DefaultStorageLocationId = attic.Id,
                CurrentStorageLocationId = garage.Id
            };
            swimSuit.ItemTags.Add(new ItemTag { Tag = tagSummer });
            swimSuit.ItemTags.Add(new ItemTag { Tag = tagSwimming });
            items.Add(swimSuit);

            // 4. Loose Missing Item
            var drill = new Item
            {
                Name = "Cordless Drill",
                DefaultContainerId = toolChest.Id,
                CurrentContainerId = null,
                DefaultStorageLocationId = garage.Id,
                CurrentStorageLocationId = office.Id
            };
            drill.ItemTags.Add(new ItemTag { Tag = tagTools });
            drill.ItemTags.Add(new ItemTag { Tag = tagValuable }); // Tagged as Valuable
            items.Add(drill);

            // 5. Limbo Item
            var gadget = new Item
            {
                Name = "Mystery Gadget (Unsorted)",
                DefaultContainerId = null,
                CurrentContainerId = null,
                DefaultStorageLocationId = null,
                CurrentStorageLocationId = null
            };
            items.Add(gadget);

            // 6. Deep Missing
            var toothbrush = new Item
            {
                Name = "Toothbrush",
                DefaultContainerId = toiletryKit.Id,
                CurrentContainerId = null,
                DefaultStorageLocationId = basement.Id,
                CurrentStorageLocationId = car.Id
            };
            toothbrush.ItemTags.Add(new ItemTag { Tag = tagTravel });
            items.Add(toothbrush);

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