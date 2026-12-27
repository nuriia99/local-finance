using LocalFinance.Domain.Recurring;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Recurring;

internal static class RecurringReconciler
{
    public static Transaction? FindMatch(
        RecurringPlan plan,
        IReadOnlyList<Transaction> transactions)
    {
        if (!plan.IsActive)
        {
            return null;
        }

        return transactions
            .Where(transaction => transaction.Date.Year == plan.NextDueDate.Year
                && transaction.Date.Month == plan.NextDueDate.Month
                && RecurringMatchingPolicy.TransactionMatchesPlan(plan, transaction))
            .OrderBy(transaction => transaction.Date)
            .ThenBy(transaction => transaction.Id)
            .FirstOrDefault();
    }
}
