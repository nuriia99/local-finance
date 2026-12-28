namespace LocalFinance.Application.Contracts.Suggestions;

public sealed record CategorySuggestionRequest(
    IReadOnlyList<CategorySuggestionTransaction> Transactions);
