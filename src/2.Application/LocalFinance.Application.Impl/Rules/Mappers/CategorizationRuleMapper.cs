using LocalFinance.Application.Contracts.Rules;
using LocalFinance.Domain.Rules;

namespace LocalFinance.Application.Impl.Rules.Mappers;

internal static class CategorizationRuleMapper
{
    public static CategorizationRuleDto Map(CategorizationRule rule)
    {
        var total = rule.MatchCount + rule.ManualOverrideCount;
        var accuracy = total == 0
            ? 0
            : (int)Math.Round(rule.MatchCount * 100.0 / total, MidpointRounding.AwayFromZero);
        return new CategorizationRuleDto(
            rule.Id,
            rule.LedgerId,
            rule.Name,
            rule.MatchPattern,
            rule.CategoryId,
            rule.Priority,
            rule.IsActive,
            rule.MatchCount,
            rule.ManualOverrideCount,
            accuracy);
    }
}
