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

        var personal = DashboardPersonalCalculator.Calculate(context);
        var joint = DashboardJointCalculator.Calculate(context);
        var categoriesReport = DashboardCategoryCalculator.Calculate(context, personal.LedgerIds);

        return DashboardResponseMapper.MapDashboard(
            selectedProfiles,
            personal.Balance,
            joint.ShareBalance,
            personal.Expenses + joint.Expenses,
            categoriesReport,
            joint.Joints);
    }
}
