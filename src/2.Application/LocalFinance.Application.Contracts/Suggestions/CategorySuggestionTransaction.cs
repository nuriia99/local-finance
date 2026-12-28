namespace LocalFinance.Application.Contracts.Suggestions;

public sealed record CategorySuggestionTransaction(
    Guid TransactionId,
    Guid LedgerId,
    string LedgerName,
    DateOnly Date,
    string Description,
    long AmountCents);
