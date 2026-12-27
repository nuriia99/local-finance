namespace LocalFinance.Application.Contracts.Recurring;

public sealed record RecurringOccurrenceDto(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    long AmountCents);
