using GearInventoryPacking.Core.Exceptions;
using GearInventoryPacking.Core.Interfaces.Repos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Infrastructure.Repositories
{
    internal class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext context;

        public UnitOfWork(AppDbContext context, ILogger<InventoryRepository> logger)
        {
            this.context = context;
            Repository = new InventoryRepository(context, logger);
        }

        public IInventoryRepository Repository { get; }

        // The one place a raw DbUpdateException becomes a Core-defined exception - Application
        // has no EF Core reference, so this is as far "up" as the EF Core type is allowed to surface.
        public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            try
            {
                return await context.SaveChangesAsync(ct).ConfigureAwait(false);
            }
            catch (DbUpdateException ex)
            {
                throw new DataPersistenceException("A database write failed.", ex);
            }
        }

        public async Task<ITransactionScope> BeginTransactionAsync(CancellationToken ct = default)
        {
            var transaction = await context.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
            return new TransactionScope(transaction);
        }

        public ValueTask DisposeAsync() => context.DisposeAsync();
    }
}
