using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Rules;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class RuleMatchMetricRepository(LocalFinanceDbContext dbContext) : IRuleMatchMetricRepository
{
    public async Task<IReadOnlyList<RuleMatchMetric>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.RuleMatchMetrics.AsNoTracking().ToArrayAsync(cancellationToken);

    public Task<RuleMatchMetric?> GetAsync(
        Guid ruleId,
        string period,
        CancellationToken cancellationToken) =>
        dbContext.RuleMatchMetrics
            .FirstOrDefaultAsync(metric => metric.RuleId == ruleId && metric.Period == period, cancellationToken);

    public async Task AddAsync(RuleMatchMetric metric, CancellationToken cancellationToken) =>
        await dbContext.RuleMatchMetrics.AddAsync(metric, cancellationToken);
}
