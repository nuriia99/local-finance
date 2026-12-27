using LocalFinance.Domain.Recurring;

namespace LocalFinance.Application.Contracts.Recurring;

public sealed record RecurringPlanDto(
    Guid Id,
    Guid LedgerId,
    RecurringPlanKind Kind,
    string Name,
    long AmountCents,
    RecurringCadence Cadence,
    int DayOfMonth,
    DateOnly NextDueDate,
    Guid? FromAccountId,
    Guid? ToAccountId,
    Guid? CategoryId,
    bool IsJointContribution,
    bool IsActive,
    DateOnly StartDate,
    DateOnly? EndDate,
    bool IsReconciled,
    Guid? MatchedTransactionId,
    DateOnly? MatchedDate,
    string? MatchedDescription,
    long? MatchedAmountCents);
