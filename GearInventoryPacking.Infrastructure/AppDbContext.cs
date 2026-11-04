using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Packing;
using GearInventoryPacking.Core.Domain.Storage;
using Microsoft.EntityFrameworkCore;

namespace GearInventoryPacking.Infrastructure
{
    public class AppDbContext : DbContext
    {
        // Bump CurrentSchemaVersion whenever a migration changes the schema shape.
        // MinimumSupportedSchemaVersion is how far back an imported backup is still
        // accepted (and then upgraded in place by the next Migrate() call); raise it
        // only if an old backup format is deliberately dropped.
        public const int CurrentSchemaVersion = 49;
        public const int MinimumSupportedSchemaVersion = 48;

        public DbSet<Item> Items => Set<Item>();
        public DbSet<Tag> Tags => Set<Tag>();
        public DbSet<ItemTag> ItemTags => Set<ItemTag>();
        public DbSet<StorageLocation> StorageLocations => Set<StorageLocation>();
        public DbSet<StorageContainer> Containers => Set<StorageContainer>();
        public DbSet<PackingList> PackingLists => Set<PackingList>();
        public DbSet<PackingListEntry> PackingListEntries => Set<PackingListEntry>();
        public DbSet<PackingContainer> PackingContainers => Set<PackingContainer>();

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public void StampDatabaseVersion()
        {
            Database.ExecuteSqlRaw($"PRAGMA user_version = {CurrentSchemaVersion};");
        }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ItemTag>()
                .HasKey(it => new { it.ItemId, it.TagId });
            modelBuilder.Entity<ItemTag>()
                .HasOne(it => it.Item)
                .WithMany(i => i.ItemTags)
                .HasForeignKey(it => it.ItemId);
            modelBuilder.Entity<ItemTag>()
                .HasOne(it => it.Tag)
                .WithMany(t => t.ItemTags)
                .HasForeignKey(it => it.TagId);

            modelBuilder.Entity<ContainerTag>()
                .HasKey(ct => new { ct.ContainerId, ct.TagId });
            modelBuilder.Entity<ContainerTag>()
                .HasOne(ct => ct.Container)
                .WithMany(c => c.ContainerTags)
                .HasForeignKey(ct => ct.ContainerId);
            modelBuilder.Entity<ContainerTag>()
                .HasOne(ct => ct.Tag)
                .WithMany(t => t.ContainerTags)
                .HasForeignKey(ct => ct.TagId);

            modelBuilder.Entity<Item>()
                .HasOne(it => it.DefaultContainer)
                .WithMany(i => i.DefaultItems)
                .HasForeignKey(it => it.DefaultContainerId)
                .IsRequired(false);
            modelBuilder.Entity<Item>()
                .HasOne(it => it.CurrentContainer)
                .WithMany(i => i.CurrentItems)
                .HasForeignKey(it => it.CurrentContainerId)
                .IsRequired(false);
            modelBuilder.Entity<Item>()
                .HasOne(it => it.DefaultStorageLocation)
                .WithMany(i => i.DefaultItems)
                .HasForeignKey(it => it.DefaultStorageLocationId)
                .IsRequired(false);
            modelBuilder.Entity<Item>()
                .HasOne(it => it.CurrentStorageLocation)
                .WithMany(i => i.CurrentItems)
                .HasForeignKey(it => it.CurrentStorageLocationId)
                .IsRequired(false);

            modelBuilder.Entity<StorageContainer>()
                .HasOne(it => it.DefaultStorageLocation)
                .WithMany(i => i.DefaultContainers)
                .HasForeignKey(it => it.DefaultStorageLocationId)
                .IsRequired(false);
            modelBuilder.Entity<StorageContainer>()
                .HasOne(it => it.CurrentStorageLocation)
                .WithMany(i => i.CurrentContainers)
                .HasForeignKey(it => it.CurrentStorageLocationId)
                .IsRequired(false);

            modelBuilder.Entity<StorageContainer>()
                .HasOne(c => c.DefaultParentContainer)
                .WithMany(c => c.DefaultChildContainers)
                .HasForeignKey(c => c.DefaultParentContainerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<StorageContainer>()
                .HasOne(c => c.CurrentParentContainer)
                .WithMany(c => c.CurrentChildContainers)
                .HasForeignKey(c => c.CurrentParentContainerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<StorageLocation>(entity =>
            {
                entity.HasIndex(location => location.Name).IsUnique();
            });

            modelBuilder.Entity<Item>(entity =>
            {
                entity.HasIndex(item => item.CurrentPath);
                entity.HasIndex(item => item.DefaultPath);
            });

            modelBuilder.Entity<StorageContainer>(entity =>
            {
                entity.HasIndex(container => container.CurrentPath);
                entity.HasIndex(container => container.DefaultPath);
            });

            // Deleting inventory a packing list refers to never blocks the delete: the
            // list just loses the link and keeps its own name for the entry or bag.
            modelBuilder.Entity<PackingList>()
                .HasOne(list => list.PackingSpotLocation)
                .WithMany()
                .HasForeignKey(list => list.PackingSpotLocationId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<PackingListEntry>()
                .HasOne(entry => entry.PackingList)
                .WithMany(list => list.Entries)
                .HasForeignKey(entry => entry.PackingListId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PackingListEntry>()
                .HasOne(entry => entry.PackingContainer)
                .WithMany(container => container.Entries)
                .HasForeignKey(entry => entry.PackingContainerId)
                .OnDelete(DeleteBehavior.SetNull);

            // No navigation collection back from Item - the inventory domain doesn't
            // know packing lists exist.
            modelBuilder.Entity<PackingListEntry>()
                .HasOne(entry => entry.InventoryItem)
                .WithMany()
                .HasForeignKey(entry => entry.InventoryItemId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<PackingContainer>()
                .HasOne(container => container.PackingList)
                .WithMany(list => list.Containers)
                .HasForeignKey(container => container.PackingListId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PackingContainer>()
                .HasOne(container => container.ParentPackingContainer)
                .WithMany(parent => parent.ChildContainers)
                .HasForeignKey(container => container.ParentPackingContainerId)
                .OnDelete(DeleteBehavior.Restrict);

            // No navigation collection back from StorageContainer - same reasoning as
            // PackingListEntry.InventoryItem above.
            modelBuilder.Entity<PackingContainer>()
                .HasOne(container => container.StorageContainer)
                .WithMany()
                .HasForeignKey(container => container.StorageContainerId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<PackingContainer>(entity =>
            {
                entity.HasIndex(container => container.Path);
            });
        }
    }

}
