using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class LedgerRepository(LocalFinanceDbContext dbContext) : ILedgerRepository
{
    public async Task<IReadOnlyList<Ledger>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Ledgers.AsNoTracking().ToArrayAsync(cancellationToken);

    public Task<Ledger?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Ledgers.FirstOrDefaultAsync(ledger => ledger.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Ledger>> ListByOwnerProfileAsync(
        Guid profileId,
        CancellationToken cancellationToken) =>
        await dbContext.Ledgers
            .Where(ledger => ledger.OwnerProfileId == profileId)
            .ToArrayAsync(cancellationToken);

    public async Task AddAsync(Ledger ledger, CancellationToken cancellationToken) =>
        await dbContext.Ledgers.AddAsync(ledger, cancellationToken);

    public void Remove(Ledger ledger) => dbContext.Ledgers.Remove(ledger);
}
