using GearInventoryPacking.Core.Interfaces.Repos;
using Microsoft.EntityFrameworkCore.Storage;

namespace GearInventoryPacking.Infrastructure.Repositories
{
    internal class TransactionScope(IDbContextTransaction transaction) : ITransactionScope
    {
        public Task CommitAsync(CancellationToken ct = default) => transaction.CommitAsync(ct);

        public Task RollbackAsync(CancellationToken ct = default) => transaction.RollbackAsync(ct);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
