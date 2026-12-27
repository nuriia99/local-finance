using LocalFinance.Domain.Recurring;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class RecurringPlanRepository(LocalFinanceDbContext dbContext) : IRecurringPlanRepository
{
    public async Task<IReadOnlyList<RecurringPlan>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.RecurringPlans.AsNoTracking().ToArrayAsync(cancellationToken);

    public Task<RecurringPlan?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.RecurringPlans.FirstOrDefaultAsync(plan => plan.Id == id, cancellationToken);

    public async Task AddAsync(RecurringPlan plan, CancellationToken cancellationToken) =>
        await dbContext.RecurringPlans.AddAsync(plan, cancellationToken);
}
