using LocalFinance.Domain.Transactions;

namespace LocalFinance.Domain.RepositoryContracts;

public interface ITransactionRepository
{
    Task<IReadOnlyList<Transaction>> ListAsync(CancellationToken cancellationToken);

    Task AddAsync(Transaction transaction, CancellationToken cancellationToken);

    Task AddRangeAsync(IReadOnlyCollection<Transaction> transactions, CancellationToken cancellationToken);
}
