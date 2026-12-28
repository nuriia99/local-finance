using LocalFinance.Domain.Imports;

namespace LocalFinance.Domain.RepositoryContracts;

public interface IImportBatchRepository
{
    Task<IReadOnlyList<ImportBatch>> ListAsync(CancellationToken cancellationToken);

    Task<bool> ExistsBySourceHashAsync(Guid ledgerId, string sourceSha256, CancellationToken cancellationToken);

    Task AddAsync(ImportBatch batch, CancellationToken cancellationToken);
}
