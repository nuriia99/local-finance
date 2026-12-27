namespace LocalFinance.Application.Contracts.Suggestions;

public sealed record CategorySuggestionSampleDto(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    long AmountCents);
