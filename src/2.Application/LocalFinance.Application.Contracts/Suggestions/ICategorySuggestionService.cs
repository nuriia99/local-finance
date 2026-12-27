using LocalFinance.Application.Contracts.Finance;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Suggestions;

public interface ICategorySuggestionService
{
    Task<OperationResult<IReadOnlyList<CategorySuggestionDto>>> ListAsync(
        DateOnly today,
        CancellationToken cancellationToken);

    Task<OperationResult<CategoryDto>> AcceptAsync(
        Guid ledgerId,
        string name,
        IReadOnlyCollection<Guid> transactionIds,
        CancellationToken cancellationToken);
}
