using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class AccountRepository(LocalFinanceDbContext dbContext) : IAccountRepository
{
    public async Task<IReadOnlyList<Account>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Accounts.AsNoTracking().ToArrayAsync(cancellationToken);

    public Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Accounts.FirstOrDefaultAsync(account => account.Id == id, cancellationToken);

    public async Task AddAsync(Account account, CancellationToken cancellationToken) =>
        await dbContext.Accounts.AddAsync(account, cancellationToken);
}
