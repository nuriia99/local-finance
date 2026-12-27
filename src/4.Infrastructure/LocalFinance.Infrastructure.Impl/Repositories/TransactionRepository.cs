using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class TransactionRepository(LocalFinanceDbContext dbContext) : ITransactionRepository
{
    public async Task<IReadOnlyList<Transaction>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Transactions.AsNoTracking().ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyList<Transaction>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken) =>
        await dbContext.Transactions
            .Where(transaction => ids.Contains(transaction.Id))
            .ToArrayAsync(cancellationToken);

    public async Task AddAsync(Transaction transaction, CancellationToken cancellationToken) =>
        await dbContext.Transactions.AddAsync(transaction, cancellationToken);

    public async Task AddRangeAsync(
        IReadOnlyCollection<Transaction> transactions,
        CancellationToken cancellationToken) =>
        await dbContext.Transactions.AddRangeAsync(transactions, cancellationToken);
}
