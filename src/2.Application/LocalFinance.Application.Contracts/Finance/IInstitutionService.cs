using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Finance;

public interface IInstitutionService
{
    Task<IReadOnlyList<InstitutionDto>> ListAsync(CancellationToken cancellationToken);

    Task<OperationResult<InstitutionDto>> CreateAsync(Guid ledgerId, string name, CancellationToken cancellationToken);
}
