using LocalFinance.Domain.Imports;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class ImportBatchRepository(LocalFinanceDbContext dbContext) : IImportBatchRepository
{
    public async Task<IReadOnlyList<ImportBatch>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.ImportBatches.AsNoTracking().ToArrayAsync(cancellationToken);

    public Task<bool> ExistsBySourceHashAsync(
        Guid ledgerId,
        string sourceSha256,
        CancellationToken cancellationToken) =>
        dbContext.ImportBatches.AnyAsync(
            batch => batch.LedgerId == ledgerId && batch.SourceSha256 == sourceSha256,
            cancellationToken);

    public async Task AddAsync(ImportBatch batch, CancellationToken cancellationToken) =>
        await dbContext.ImportBatches.AddAsync(batch, cancellationToken);
}
