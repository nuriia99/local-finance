using LocalFinance.Domain.Recurring;

namespace LocalFinance.Application.Contracts.Recurring;

public sealed record RecurringCandidateDto(
    Guid LedgerId,
    string LedgerName,
    Guid AccountId,
    string AccountName,
    string Name,
    long AmountCents,
    RecurringCadence Cadence,
    int DayOfMonth,
    DateOnly NextDueDate,
    DateOnly StartDate,
    string Reason,
    IReadOnlyList<RecurringOccurrenceDto> Occurrences);
