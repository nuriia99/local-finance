using LocalFinance.Application.Contracts.Dashboard;
using LocalFinance.Application.Impl.Dashboard.Mappers;
using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Dashboard;

internal static class DashboardJointCalculator
{
    public static DashboardJointSummary Calculate(DashboardReportContext context)
    {
        if (context.HasDemo)
        {
            return new DashboardJointSummary(0, 0, []);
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

        return new DashboardJointSummary(shareBalance, expenses, joints);
    }

    private static DashboardJointReport? BuildJoint(Ledger joint, DashboardReportContext context)
    {
        var members = context.MembersByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<JointMember>();
        if (members.Count == 0 || !members.Any(member => context.SelectedProfileIds.Contains(member.ProfileId)))
        {
            return null;
        }

        var shares = context.SharesByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<JointShare>();
        var monthlyExpenses = (context.TransactionsByLedger.GetValueOrDefault(joint.Id) ?? Array.Empty<Transaction>())
            .Where(transaction => DashboardExpensePolicy.IsCurrentMonthExpense(transaction, context.Today))
            .ToArray();
        var totalBalance = context.BalancesByLedger.GetValueOrDefault(joint.Id);

        var memberDtos = members
            .OrderBy(member => member.ProfileId)
            .Select(member => BuildMember(member, context, shares, monthlyExpenses, totalBalance))
            .ToArray();

        var dto = DashboardResponseMapper.MapJoint(joint, totalBalance, memberDtos);
        return new DashboardJointReport(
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
}
