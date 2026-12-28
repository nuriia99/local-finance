using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Domain.Institutions;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Finance;

public sealed class InstitutionService(
    IInstitutionRepository institutions,
    ILedgerRepository ledgers,
    IUnitOfWork unitOfWork) : IInstitutionService
{
    public async Task<IReadOnlyList<InstitutionDto>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await institutions.ListAsync(cancellationToken);
        return all
            .OrderBy(institution => institution.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ToDto)
            .ToArray();
    }

    public async Task<OperationResult<InstitutionDto>> CreateAsync(
        Guid ledgerId,
        string name,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult<InstitutionDto>.Failure("institution_name_required", "El nombre de la institucion es obligatorio.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > Institution.MaxNameLength)
        {
            return OperationResult<InstitutionDto>.Failure("institution_name_too_long", $"El nombre no puede superar {Institution.MaxNameLength} caracteres.");
        }

        if (await ledgers.GetByIdAsync(ledgerId, cancellationToken) is null)
        {
            return OperationResult<InstitutionDto>.Failure("ledger_not_found", "El ledger no existe.");
        }

        var existing = await institutions.ListAsync(cancellationToken);
        if (existing.Any(item => item.LedgerId == ledgerId && string.Equals(item.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult<InstitutionDto>.Failure("institution_name_duplicate", "Ya existe una institucion con ese nombre en el ledger.");
        }

        var institution = Institution.Create(ledgerId, trimmed);
        await institutions.AddAsync(institution, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<InstitutionDto>.Success(ToDto(institution));
    }

    private static InstitutionDto ToDto(Institution institution) =>
        new(institution.Id, institution.LedgerId, institution.Name);
}
