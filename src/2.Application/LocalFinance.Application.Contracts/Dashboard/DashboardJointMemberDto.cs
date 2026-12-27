namespace LocalFinance.Application.Contracts.Dashboard;

public sealed record DashboardJointMemberDto(
    Guid ProfileId,
    string Name,
    int ShareBasisPoints,
    long ShareBalanceCents,
    long CurrentMonthExpenseShareCents,
    bool IsSelected);
