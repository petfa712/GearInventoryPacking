using GearInventoryPacking.Core.Interfaces.Repos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GearInventoryPacking.Infrastructure.Repositories
{
    public class UnitOfWorkFactory(
        IDbContextFactory<AppDbContext> contextFactory,
        ILogger<InventoryRepository> repositoryLogger) : IUnitOfWorkFactory
    {
        public IUnitOfWork Create() => new UnitOfWork(contextFactory.CreateDbContext(), repositoryLogger);
    }
}
