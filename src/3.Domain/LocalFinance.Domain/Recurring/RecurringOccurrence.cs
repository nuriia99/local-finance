namespace LocalFinance.Domain.Recurring;

public sealed record RecurringOccurrence(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    long AmountCents);
