using LocalFinance.Domain.Ledgers;

namespace LocalFinance.Application.Impl.Dashboard;

internal static class DashboardPersonalCalculator
{
    public static DashboardPersonalSummary Calculate(DashboardReportContext context)
    {
        var personalLedgers = context.Ledgers
            .Where(ledger => ledger.OwnerProfileId is { } ownerId
                && context.SelectedProfileIds.Contains(ownerId)
                && (context.HasDemo ? ledger.Kind == LedgerKind.Demo : ledger.Kind == LedgerKind.Personal))
            .ToArray();
        var personalLedgerIds = personalLedgers.Select(ledger => ledger.Id).ToHashSet();

        var balance = personalLedgers.Sum(ledger => context.BalancesByLedger.GetValueOrDefault(ledger.Id));
        var expenses = context.Transactions
            .Where(transaction => personalLedgerIds.Contains(transaction.LedgerId)
                && DashboardExpensePolicy.IsCurrentMonthExpense(transaction, context.Today))
            .Sum(transaction => -transaction.AmountCents);

        return new DashboardPersonalSummary(balance, expenses, personalLedgerIds);
    }
}
