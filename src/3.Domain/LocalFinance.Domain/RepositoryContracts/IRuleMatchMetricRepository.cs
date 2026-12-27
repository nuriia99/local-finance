using LocalFinance.Domain.Rules;

namespace LocalFinance.Domain.RepositoryContracts;

public interface IRuleMatchMetricRepository
{
    Task<IReadOnlyList<RuleMatchMetric>> ListAsync(CancellationToken cancellationToken);

    Task<RuleMatchMetric?> GetAsync(Guid ruleId, string period, CancellationToken cancellationToken);

    Task AddAsync(RuleMatchMetric metric, CancellationToken cancellationToken);
}
