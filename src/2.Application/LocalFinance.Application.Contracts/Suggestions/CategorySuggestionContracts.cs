using LocalFinance.Application.Contracts.Finance;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Suggestions;

public sealed record CategorySuggestionSampleDto(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    long AmountCents);

public sealed record CategorySuggestionDto(
    Guid LedgerId,
    string LedgerName,
    string Name,
    string Reason,
    long TotalAmountCents,
    IReadOnlyList<CategorySuggestionSampleDto> Samples);

public interface ICategorySuggestionService
{
    Task<IReadOnlyList<CategorySuggestionDto>> ListAsync(DateOnly today, CancellationToken cancellationToken);

    Task<OperationResult<CategoryDto>> AcceptAsync(
        Guid ledgerId,
        string name,
        IReadOnlyCollection<Guid> transactionIds,
        CancellationToken cancellationToken);
}
