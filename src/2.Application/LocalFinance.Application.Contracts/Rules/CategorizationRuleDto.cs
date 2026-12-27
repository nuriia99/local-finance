namespace LocalFinance.Application.Contracts.Rules;

public sealed record CategorizationRuleDto(
    Guid Id,
    Guid LedgerId,
    string Name,
    string MatchPattern,
    Guid CategoryId,
    int Priority,
    bool IsActive,
    int MatchCount,
    int ManualOverrideCount,
    int AccuracyPercent);
