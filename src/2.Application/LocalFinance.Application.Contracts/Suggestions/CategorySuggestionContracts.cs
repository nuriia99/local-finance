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

public sealed record CategorySuggestionTransaction(
    Guid TransactionId,
    Guid LedgerId,
    string LedgerName,
    DateOnly Date,
    string Description,
    long AmountCents);

public sealed record CategorySuggestionRequest(
    IReadOnlyList<CategorySuggestionTransaction> Transactions);

public sealed record CategorySuggestionProposal(
    Guid LedgerId,
    string Name,
    string Reason,
    IReadOnlyList<Guid> TransactionIds);

public interface ICategorySuggestionModel
{
    Task<OperationResult<IReadOnlyList<CategorySuggestionProposal>>> SuggestAsync(
        CategorySuggestionRequest request,
        CancellationToken cancellationToken);
}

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
