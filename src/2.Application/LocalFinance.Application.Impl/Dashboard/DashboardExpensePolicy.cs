using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Dashboard;

internal static class DashboardExpensePolicy
{
    public static bool IsCurrentMonthExpense(Transaction transaction, DateOnly today) =>
        transaction.Kind == TransactionKind.Normal
        && transaction.AmountCents < 0
        && transaction.Date.Year == today.Year
        && transaction.Date.Month == today.Month;
}
