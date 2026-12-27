using LocalFinance.XCutting;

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

public interface ICategorizationRuleService
{
    Task<IReadOnlyList<CategorizationRuleDto>> ListAsync(CancellationToken cancellationToken);

    Task<OperationResult<CategorizationRuleDto>> CreateAsync(
        Guid ledgerId,
        string name,
        string matchPattern,
        Guid categoryId,
        int priority,
        CancellationToken cancellationToken);

    Task<OperationResult> SetActiveAsync(Guid ruleId, bool isActive, CancellationToken cancellationToken);

    Task<OperationResult<int>> ApplyRulesAsync(Guid ledgerId, CancellationToken cancellationToken);
}
