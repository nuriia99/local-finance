using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Domain.Accounts;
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
            today);

        var personal = CalculatePersonal(context);
        var joint = CalculateJoints(context);

        return new DashboardDto(
            selectedProfiles.Select(profile => new DashboardProfileDto(profile.Id, profile.Name)).ToArray(),
            personal.Balance,
            joint.ShareBalance,
            personal.Balance + joint.ShareBalance,
            personal.Expenses + joint.Expenses,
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

        return new PersonalSummary(balance, expenses);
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

        var dto = new DashboardJointDto(joint.Id, joint.Name, totalBalance, memberDtos);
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

        return new DashboardJointMemberDto(
            member.ProfileId,
            context.ProfileMap.GetValueOrDefault(member.ProfileId)?.Name ?? "Desconocido",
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

    private sealed record PersonalSummary(long Balance, long Expenses);

    private sealed record JointSummary(long ShareBalance, long Expenses, IReadOnlyList<DashboardJointDto> Joints);

    private sealed record JointReport(DashboardJointDto Dto, long SelectedShareBalance, long SelectedExpenses);
}
