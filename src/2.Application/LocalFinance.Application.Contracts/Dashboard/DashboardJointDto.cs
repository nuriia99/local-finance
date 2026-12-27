namespace LocalFinance.Application.Contracts.Dashboard;

public sealed record DashboardJointDto(
    Guid LedgerId,
    string Name,
    long TotalBalanceCents,
    IReadOnlyList<DashboardJointMemberDto> Members);
