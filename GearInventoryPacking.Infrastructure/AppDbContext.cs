using GearInventoryPacking.Core.Domain.Items;
using GearInventoryPacking.Core.Domain.Storage;
using Microsoft.EntityFrameworkCore;

namespace GearInventoryPacking.Infrastructure
{
    public class AppDbContext : DbContext
    {
        public DbSet<Item> Items => Set<Item>();
        public DbSet<Tag> Tags => Set<Tag>();
        public DbSet<ItemTag> ItemTags => Set<ItemTag>();
        public DbSet<StorageLocation> StorageLocations => Set<StorageLocation>();
        public DbSet<StorageContainer> Containers => Set<StorageContainer>();

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public void StampDatabaseVersion()
        {
            Database.ExecuteSqlRaw("PRAGMA user_version = 48;");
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
        }
    }

}
