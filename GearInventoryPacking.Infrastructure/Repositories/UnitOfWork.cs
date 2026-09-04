using GearInventoryPacking.Core.Interfaces.Repos;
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

        public Task<int> SaveChangesAsync(CancellationToken ct = default) => context.SaveChangesAsync(ct);

        public async Task<ITransactionScope> BeginTransactionAsync(CancellationToken ct = default)
        {
            var transaction = await context.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
            return new TransactionScope(transaction);
        }

        public ValueTask DisposeAsync() => context.DisposeAsync();
    }
}
