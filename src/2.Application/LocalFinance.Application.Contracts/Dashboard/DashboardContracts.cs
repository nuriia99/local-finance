using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Dashboard;

public sealed record DashboardProfileDto(Guid Id, string Name);

public sealed record DashboardJointMemberDto(
    Guid ProfileId,
    string Name,
    int ShareBasisPoints,
    long ShareBalanceCents,
    long CurrentMonthExpenseShareCents,
    bool IsSelected);

public sealed record DashboardJointDto(
    Guid LedgerId,
    string Name,
    long TotalBalanceCents,
    IReadOnlyList<DashboardJointMemberDto> Members);

public sealed record DashboardCategoryDto(string Name, long ExpensesCents);

public sealed record DashboardDto(
    IReadOnlyList<DashboardProfileDto> SelectedProfiles,
    long PersonalBalanceCents,
    long JointShareCents,
    long NetWorthCents,
    long CurrentMonthExpensesCents,
    IReadOnlyList<DashboardCategoryDto> Categories,
    IReadOnlyList<DashboardJointDto> Joints);

public interface IDashboardService
{
    Task<OperationResult<DashboardDto>> GetAsync(
        IReadOnlyCollection<Guid> profileIds,
        DateOnly today,
        CancellationToken cancellationToken);
}
