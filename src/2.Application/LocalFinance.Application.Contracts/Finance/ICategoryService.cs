using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Finance;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken cancellationToken);

    Task<OperationResult<CategoryDto>> CreateAsync(Guid ledgerId, string name, CancellationToken cancellationToken);
}
