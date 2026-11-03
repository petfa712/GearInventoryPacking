namespace GearInventoryPacking.Core.Interfaces.Repos
{
    public interface IUnitOfWork : IAsyncDisposable
    {
        IInventoryRepository Repository { get; }

        IPackingListRepository PackingRepository { get; }

        Task<int> SaveChangesAsync(CancellationToken ct = default);

        Task<ITransactionScope> BeginTransactionAsync(CancellationToken ct = default);
    }

    public interface ITransactionScope : IAsyncDisposable
    {
        Task CommitAsync(CancellationToken ct = default);

        Task RollbackAsync(CancellationToken ct = default);
    }

    public interface IUnitOfWorkFactory
    {
        IUnitOfWork Create();
    }
}
