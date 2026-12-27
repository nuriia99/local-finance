using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Application.Impl.Dashboard.Mappers;
using LocalFinance.Domain.Accounts;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Dashboard;

internal static class DashboardReportCalculator
{
    public static DashboardDto Build(
        IReadOnlyList<Profile> selectedProfiles,
        IReadOnlyDictionary<Guid, Profile> profileMap,
        IReadOnlyList<Ledger> ledgers,
        IReadOnlyList<Account> accounts,
        IReadOnlyList<Transaction> transactions,
        IReadOnlyList<JointMember> jointMembers,
        IReadOnlyList<JointShare> jointShares,
        IReadOnlyList<Category> categories,
        DateOnly today)
    {
        var context = DashboardReportContextMapper.Map(
            selectedProfiles,
            profileMap,
            ledgers,
            accounts,
            transactions,
            jointMembers,
            jointShares,
            categories,
            today);

        var personal = CalculatePersonal(context);
        var joint = CalculateJoints(context);
        var categoriesReport = CalculateCategories(context, personal.LedgerIds);

        return DashboardResponseMapper.MapDashboard(
            selectedProfiles,
            personal.Balance,
            joint.ShareBalance,
            personal.Expenses + joint.Expenses,
            categoriesReport,
            joint.Joints);
    }

    private static PersonalSummary CalculatePersonal(DashboardReportContext context)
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
                && IsCurrentMonthExpense(transaction, context.Today))
            .Sum(transaction => -transaction.AmountCents);

        return new PersonalSummary(balance, expenses, personalLedgerIds);
    }

    private static IReadOnlyList<DashboardCategoryDto> CalculateCategories(
        DashboardReportContext context,
        HashSet<Guid> personalLedgerIds)
    {
        var totals = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        foreach (var transaction in context.Transactions.Where(transaction =>
            personalLedgerIds.Contains(transaction.LedgerId)
            && IsCurrentMonthExpense(transaction, context.Today)))
        {
            AddCategoryExpense(totals, context, transaction, -transaction.AmountCents);
        }

        if (!context.HasDemo)
        {
            foreach (var joint in context.Ledgers.Where(ledger => ledger.Kind == LedgerKind.Joint))
            {
                var members = context.MembersByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<JointMember>();
                var selectedMembers = members.Where(member => context.SelectedProfileIds.Contains(member.ProfileId)).ToArray();
                if (selectedMembers.Length == 0)
                {
                    continue;
                }

                var shares = context.SharesByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<JointShare>();
                foreach (var transaction in (context.TransactionsByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<Transaction>())
                    .Where(transaction => IsCurrentMonthExpense(transaction, context.Today)))
                {
                    foreach (var member in selectedMembers)
                    {
                        var share = JointSharePolicy.ResolveShareBasisPoints(shares, member.ProfileId, transaction.Date);
                        AddCategoryExpense(
                            totals,
                            context,
                            transaction,
                            JointSharePolicy.Allocate(-transaction.AmountCents, share));
                    }
                }
            }
        }

        return totals
            .Where(pair => pair.Value > 0)
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(pair => new DashboardCategoryDto(pair.Key, pair.Value))
            .ToArray();
    }

    private static void AddCategoryExpense(
        IDictionary<string, long> totals,
        DashboardReportContext context,
        Transaction transaction,
        long amountCents)
    {
        var name = transaction.CategoryId is { } categoryId
            && context.CategoryNames.TryGetValue(categoryId, out var categoryName)
                ? categoryName
                : "Sin categoria";
        var current = totals.TryGetValue(name, out var existing) ? existing : 0;
        totals[name] = current + amountCents;
    }

    private static JointSummary CalculateJoints(DashboardReportContext context)
    {
        if (context.HasDemo)
        {
            return new JointSummary(0, 0, []);
        }

        long shareBalance = 0;
        long expenses = 0;
        var joints = new List<DashboardJointDto>();

        foreach (var joint in context.Ledgers.Where(ledger => ledger.Kind == LedgerKind.Joint))
        {
            var report = BuildJoint(joint, context);
            if (report is null)
            {
                continue;
            }

            shareBalance += report.SelectedShareBalance;
            expenses += report.SelectedExpenses;
            joints.Add(report.Dto);
        }

        return new JointSummary(shareBalance, expenses, joints);
    }

    private static JointReport? BuildJoint(Ledger joint, DashboardReportContext context)
    {
        var members = context.MembersByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<JointMember>();
        if (members.Count == 0 || !members.Any(member => context.SelectedProfileIds.Contains(member.ProfileId)))
        {
            return null;
        }

        var shares = context.SharesByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<JointShare>();
        var monthlyExpenses = (context.TransactionsByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<Transaction>())
            .Where(transaction => IsCurrentMonthExpense(transaction, context.Today))
            .ToArray();
        var totalBalance = context.BalancesByLedger.GetValueOrDefault(joint.Id);

        var memberDtos = members
            .OrderBy(member => member.ProfileId)
            .Select(member => BuildMember(member, context, shares, monthlyExpenses, totalBalance))
            .ToArray();

        var dto = DashboardResponseMapper.MapJoint(joint, totalBalance, memberDtos);
        return new JointReport(
            dto,
            memberDtos.Where(member => member.IsSelected).Sum(member => member.ShareBalanceCents),
            memberDtos.Where(member => member.IsSelected).Sum(member => member.CurrentMonthExpenseShareCents));
    }

    private static DashboardJointMemberDto BuildMember(
        JointMember member,
        DashboardReportContext context,
        IReadOnlyList<JointShare> shares,
        IReadOnlyList<Transaction> monthlyExpenses,
        long totalBalance)
    {
        var currentShare = JointSharePolicy.ResolveShareBasisPoints(shares, member.ProfileId, context.Today);
        var memberBalance = JointSharePolicy.Allocate(totalBalance, currentShare);
        var memberExpenses = monthlyExpenses.Sum(transaction => JointSharePolicy.Allocate(
            -transaction.AmountCents,
            JointSharePolicy.ResolveShareBasisPoints(shares, member.ProfileId, transaction.Date)));

        return DashboardResponseMapper.MapMember(
            member,
            context.ProfileMap.GetValueOrDefault(member.ProfileId),
            currentShare,
            memberBalance,
            memberExpenses,
            context.SelectedProfileIds.Contains(member.ProfileId));
    }

    private static bool IsCurrentMonthExpense(Transaction transaction, DateOnly today) =>
        transaction.Kind == TransactionKind.Normal
        && transaction.AmountCents < 0
        && transaction.Date.Year == today.Year
        && transaction.Date.Month == today.Month;

    private sealed record PersonalSummary(long Balance, long Expenses, HashSet<Guid> LedgerIds);

    private sealed record JointSummary(long ShareBalance, long Expenses, IReadOnlyList<DashboardJointDto> Joints);

    private sealed record JointReport(DashboardJointDto Dto, long SelectedShareBalance, long SelectedExpenses);
}
