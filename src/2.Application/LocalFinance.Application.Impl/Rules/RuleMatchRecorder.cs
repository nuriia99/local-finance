using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Rules;

namespace LocalFinance.Application.Impl.Rules;

public sealed class RuleMatchRecorder(IRuleMatchMetricRepository metrics)
{
    private readonly Dictionary<(Guid RuleId, string Period), RuleMatchMetric> cache = [];

    public async Task RecordMatchAsync(
        CategorizationRule rule,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        rule.RecordMatch();
        var metric = await GetOrCreateMetricAsync(rule, date, cancellationToken);
        metric.IncrementMatched();
    }

    public async Task RecordOverrideAsync(
        CategorizationRule rule,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        rule.RecordManualOverride();
        var metric = await GetOrCreateMetricAsync(rule, date, cancellationToken);
        metric.IncrementManualOverrides();
    }

    private async Task<RuleMatchMetric> GetOrCreateMetricAsync(
        CategorizationRule rule,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var period = RuleMatchMetric.PeriodFor(date);
        var key = (rule.Id, period);
        if (cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var metric = await metrics.GetAsync(rule.Id, period, cancellationToken);
        if (metric is null)
        {
            metric = RuleMatchMetric.Create(rule.LedgerId, rule.Id, period);
            await metrics.AddAsync(metric, cancellationToken);
        }

        cache[key] = metric;
        return metric;
    }
}
