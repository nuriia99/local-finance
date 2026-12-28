using LocalFinance.Application.Contracts.Dashboard;

namespace LocalFinance.Application.Impl.Dashboard;

internal sealed record DashboardJointSummary(
    long ShareBalance,
    long Expenses,
    IReadOnlyList<DashboardJointDto> Joints);
