using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Rules;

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
