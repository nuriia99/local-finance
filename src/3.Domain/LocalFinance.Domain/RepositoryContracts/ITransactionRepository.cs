using LocalFinance.Domain.Transactions;

namespace LocalFinance.Domain.RepositoryContracts;

public interface ITransactionRepository
{
    Task<IReadOnlyList<Transaction>> ListAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Transaction>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task AddAsync(Transaction transaction, CancellationToken cancellationToken);

    Task AddRangeAsync(IReadOnlyCollection<Transaction> transactions, CancellationToken cancellationToken);
}
