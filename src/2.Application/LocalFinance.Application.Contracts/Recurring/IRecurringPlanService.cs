using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Recurring;

public interface IRecurringPlanService
{
    Task<IReadOnlyList<RecurringPlanDto>> ListAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<RecurringCandidateDto>> DetectCandidatesAsync(DateOnly today, CancellationToken cancellationToken);

    Task<OperationResult<RecurringPlanDto>> CreateAsync(
        CreateRecurringPlanRequest request,
        CancellationToken cancellationToken);

    Task<OperationResult> SetActiveAsync(Guid planId, bool isActive, CancellationToken cancellationToken);
}
