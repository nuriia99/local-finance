using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Persistence;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class UnitOfWork(LocalFinanceDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
