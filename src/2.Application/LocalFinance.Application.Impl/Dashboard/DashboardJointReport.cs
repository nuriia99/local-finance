using LocalFinance.Application.Contracts.Dashboard;

namespace LocalFinance.Application.Impl.Dashboard;

internal sealed record DashboardJointReport(
    DashboardJointDto Dto,
    long SelectedShareBalance,
    long SelectedExpenses);
