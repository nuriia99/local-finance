namespace LocalFinance.Application.Contracts.Dashboard;

public sealed record DashboardDto(
    IReadOnlyList<DashboardProfileDto> SelectedProfiles,
    long PersonalBalanceCents,
    long JointShareCents,
    long NetWorthCents,
    long CurrentMonthExpensesCents,
    IReadOnlyList<DashboardCategoryDto> Categories,
    IReadOnlyList<DashboardJointDto> Joints);
