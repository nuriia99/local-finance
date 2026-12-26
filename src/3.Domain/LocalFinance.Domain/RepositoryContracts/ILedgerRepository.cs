using LocalFinance.Domain.Ledgers;

namespace LocalFinance.Domain.RepositoryContracts;

public interface ILedgerRepository
{
    Task<IReadOnlyList<Ledger>> ListAsync(CancellationToken cancellationToken);

    Task<Ledger?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Ledger>> ListByOwnerProfileAsync(Guid profileId, CancellationToken cancellationToken);

    Task AddAsync(Ledger ledger, CancellationToken cancellationToken);

    void Remove(Ledger ledger);
}
