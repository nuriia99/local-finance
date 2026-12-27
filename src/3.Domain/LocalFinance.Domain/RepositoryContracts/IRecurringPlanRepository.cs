using LocalFinance.Domain.Recurring;

namespace LocalFinance.Domain.RepositoryContracts;

public interface IRecurringPlanRepository
{
    Task<IReadOnlyList<RecurringPlan>> ListAsync(CancellationToken cancellationToken);

    Task<RecurringPlan?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(RecurringPlan plan, CancellationToken cancellationToken);
}
