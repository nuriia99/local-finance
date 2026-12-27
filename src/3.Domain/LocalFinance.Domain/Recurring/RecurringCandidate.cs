namespace LocalFinance.Domain.Recurring;

public sealed record RecurringCandidate(
    Guid LedgerId,
    Guid AccountId,
    string Name,
    long AmountCents,
    RecurringCadence Cadence,
    int DayOfMonth,
    DateOnly NextDueDate,
    DateOnly StartDate,
    string Reason,
    IReadOnlyList<RecurringOccurrence> Occurrences);
