using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Dashboard;

internal static class DashboardCategoryCalculator
{
    public static IReadOnlyList<DashboardCategoryDto> Calculate(
        DashboardReportContext context,
        HashSet<Guid> personalLedgerIds)
    {
        var totals = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        AddPersonalExpenses(totals, context, personalLedgerIds);

        if (!context.HasDemo)
        {
            AddJointExpenses(totals, context);
        }

        return ToDtos(totals);
    }

    private static void AddPersonalExpenses(
        IDictionary<string, long> totals,
        DashboardReportContext context,
        HashSet<Guid> personalLedgerIds)
    {
        foreach (var transaction in context.Transactions.Where(transaction =>
            personalLedgerIds.Contains(transaction.LedgerId)
            && IsCurrentMonthExpense(transaction, context.Today)))
        {
            AddExpense(totals, context, transaction, -transaction.AmountCents);
        }
    }

    private static void AddJointExpenses(
        IDictionary<string, long> totals,
        DashboardReportContext context)
    {
        foreach (var joint in context.Ledgers.Where(ledger => ledger.Kind == LedgerKind.Joint))
        {
            AddJointExpenses(totals, context, joint);
        }
    }

    private static void AddJointExpenses(
        IDictionary<string, long> totals,
        DashboardReportContext context,
        Ledger joint)
    {
        var members = context.MembersByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<JointMember>();
        var selectedMembers = members.Where(member => context.SelectedProfileIds.Contains(member.ProfileId)).ToArray();
        if (selectedMembers.Length == 0)
        {
            return;
        }

        var shares = context.SharesByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<JointShare>();
        var monthlyExpenses = (context.TransactionsByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<Transaction>())
            .Where(transaction => IsCurrentMonthExpense(transaction, context.Today));

        foreach (var transaction in monthlyExpenses)
        {
            foreach (var member in selectedMembers)
            {
                var share = JointSharePolicy.ResolveShareBasisPoints(shares, member.ProfileId, transaction.Date);
                AddExpense(
                    totals,
                    context,
                    transaction,
                    JointSharePolicy.Allocate(-transaction.AmountCents, share));
            }
        }
    }

    private static void AddExpense(
        IDictionary<string, long> totals,
        DashboardReportContext context,
        Transaction transaction,
        long amountCents)
    {
        var name = ResolveCategoryName(context, transaction);
        var current = totals.TryGetValue(name, out var existing) ? existing : 0;
        totals[name] = current + amountCents;
    }

    private static string ResolveCategoryName(DashboardReportContext context, Transaction transaction) =>
        transaction.CategoryId is { } categoryId
        && context.CategoryNames.TryGetValue(categoryId, out var categoryName)
            ? categoryName
            : "Sin categoria";

    private static IReadOnlyList<DashboardCategoryDto> ToDtos(IReadOnlyDictionary<string, long> totals) =>
        totals
            .Where(pair => pair.Value > 0)
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(pair => new DashboardCategoryDto(pair.Key, pair.Value))
            .ToArray();

    private static bool IsCurrentMonthExpense(Transaction transaction, DateOnly today) =>
        transaction.Kind == TransactionKind.Normal
        && transaction.AmountCents < 0
        && transaction.Date.Year == today.Year
        && transaction.Date.Month == today.Month;
}
