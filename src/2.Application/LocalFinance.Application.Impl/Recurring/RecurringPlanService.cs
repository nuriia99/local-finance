using LocalFinance.Application.Contracts.Recurring;
using LocalFinance.Application.Impl.Recurring.Mappers;
using LocalFinance.Domain.Recurring;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Recurring;

public sealed class RecurringPlanService(
    IRecurringPlanRepository plans,
    ITransactionRepository transactions,
    IUnitOfWork unitOfWork,
    RecurringPlanValidator validator,
    RecurringCandidateService candidates) : IRecurringPlanService
{
    public async Task<IReadOnlyList<RecurringPlanDto>> ListAsync(CancellationToken cancellationToken)
    {
        var allPlans = await plans.ListAsync(cancellationToken);
        var allTransactions = await transactions.ListAsync(cancellationToken);
        return allPlans
            .OrderBy(plan => plan.IsActive ? 0 : 1)
            .ThenBy(plan => plan.NextDueDate)
            .ThenBy(plan => plan.Name, StringComparer.OrdinalIgnoreCase)
            .Select(plan => RecurringPlanMapper.Map(plan, RecurringReconciler.FindMatch(plan, allTransactions)))
            .ToArray();
    }

    public Task<IReadOnlyList<RecurringCandidateDto>> DetectCandidatesAsync(
        DateOnly today,
        CancellationToken cancellationToken) =>
        candidates.DetectAsync(today, cancellationToken);

    public async Task<OperationResult<RecurringPlanDto>> CreateAsync(
        CreateRecurringPlanRequest request,
        CancellationToken cancellationToken)
    {
        var error = await validator.ValidateAsync(request, cancellationToken);
        if (error is not null)
        {
            return OperationResult<RecurringPlanDto>.Failure(error);
        }

        var plan = RecurringPlan.Create(
            request.LedgerId,
            request.Kind,
            request.Name,
            request.AmountCents,
            request.DayOfMonth,
            request.NextDueDate,
            request.StartDate,
            request.FromAccountId,
            request.ToAccountId,
            request.CategoryId,
            request.IsJointContribution);

        await plans.AddAsync(plan, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<RecurringPlanDto>.Success(RecurringPlanMapper.Map(plan, null));
    }

    public async Task<OperationResult> SetActiveAsync(
        Guid planId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var plan = await plans.GetByIdAsync(planId, cancellationToken);
        if (plan is null)
        {
            return OperationResult.Failure("recurring_plan_not_found", "El plan recurrente no existe.");
        }

        plan.SetActive(isActive);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }
}
