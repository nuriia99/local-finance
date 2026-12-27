using LocalFinance.Application.Contracts.Imports;
using LocalFinance.Domain.Imports;
using LocalFinance.Domain.RepositoryContracts;

namespace LocalFinance.Application.Impl.Imports;

public sealed class UpdateStatusService(
    IInstitutionRepository institutions,
    IImportBatchRepository importBatches) : IUpdateStatusService
{
    public async Task<UpdateStatusDto> GetStatusAsync(DateOnly today, CancellationToken cancellationToken)
    {
        var allInstitutions = await institutions.ListAsync(cancellationToken);
        var completedBatches = (await importBatches.ListAsync(cancellationToken))
            .Where(batch => batch.Status == ImportBatchStatus.Completed)
            .ToArray();
        var lastImportByInstitution = completedBatches
            .GroupBy(batch => batch.InstitutionId)
            .ToDictionary(group => group.Key, group => group.Max(batch => batch.ImportedAt));

        var statuses = allInstitutions
            .Select(institution =>
            {
                var lastImport = lastImportByInstitution.TryGetValue(institution.Id, out var importedAt)
                    ? importedAt
                    : (DateTimeOffset?)null;
                var localLast = lastImport?.ToLocalTime();
                var isPending = localLast is null
                    || localLast.Value.Year != today.Year
                    || localLast.Value.Month != today.Month;
                return new InstitutionUpdateStatusDto(institution.Id, institution.LedgerId, institution.Name, lastImport, isPending);
            })
            .OrderBy(status => status.IsPending ? 0 : 1)
            .ThenBy(status => status.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new UpdateStatusDto(
            completedBatches.Length == 0 ? null : completedBatches.Max(batch => batch.ImportedAt),
            statuses,
            statuses.Where(status => status.IsPending).ToArray());
    }
}
