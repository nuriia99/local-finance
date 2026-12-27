namespace LocalFinance.Domain.Rules;

public static class CategorizationRuleMatcher
{
    public static CategorizationRule? FindMatch(
        IEnumerable<CategorizationRule> rules,
        string description) =>
        rules
            .Where(rule => rule.IsActive)
            .OrderBy(rule => rule.Priority)
            .ThenBy(rule => rule.CreatedAt)
            .FirstOrDefault(rule => rule.Matches(description));
}
