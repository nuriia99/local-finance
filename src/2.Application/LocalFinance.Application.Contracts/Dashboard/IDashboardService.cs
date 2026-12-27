using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Dashboard;

public interface IDashboardService
{
    Task<OperationResult<DashboardDto>> GetAsync(
        IReadOnlyCollection<Guid> profileIds,
        DateOnly today,
        CancellationToken cancellationToken);
}
