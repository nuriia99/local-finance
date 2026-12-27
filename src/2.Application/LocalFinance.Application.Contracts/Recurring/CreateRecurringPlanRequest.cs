using LocalFinance.Domain.Recurring;

namespace LocalFinance.Application.Contracts.Recurring;

public sealed record CreateRecurringPlanRequest(
    Guid LedgerId,
    RecurringPlanKind Kind,
    string Name,
    long AmountCents,
    int DayOfMonth,
    DateOnly StartDate,
    DateOnly NextDueDate,
    Guid? FromAccountId,
    Guid? ToAccountId,
    Guid? CategoryId,
    bool IsJointContribution);
