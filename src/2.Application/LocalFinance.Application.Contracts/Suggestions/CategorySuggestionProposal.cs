namespace LocalFinance.Application.Contracts.Suggestions;

public sealed record CategorySuggestionProposal(
    Guid LedgerId,
    string Name,
    string Reason,
    IReadOnlyList<Guid> TransactionIds);
