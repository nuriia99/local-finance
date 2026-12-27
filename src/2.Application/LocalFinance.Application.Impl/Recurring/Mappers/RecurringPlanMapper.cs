using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Domain.Recurring;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Recurring.Mappers;

internal static class RecurringPlanMapper
{
    public static RecurringPlanDto Map(RecurringPlan plan, Transaction? matchedTransaction) =>
        new(
            plan.Id,
            plan.LedgerId,
            plan.Kind,
            plan.Name,
            plan.AmountCents,
            plan.Cadence,
            plan.DayOfMonth,
            plan.NextDueDate,
            plan.FromAccountId,
            plan.ToAccountId,
            plan.CategoryId,
            plan.IsJointContribution,
            plan.IsActive,
            plan.StartDate,
            plan.EndDate,
            matchedTransaction is not null,
            matchedTransaction?.Id,
            matchedTransaction?.Date,
            matchedTransaction?.Description,
            matchedTransaction?.AmountCents);
}
