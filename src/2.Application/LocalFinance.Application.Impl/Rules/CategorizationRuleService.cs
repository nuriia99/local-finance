using LocalFinance.Application.Contracts.Rules;
using LocalFinance.Application.Impl.Rules.Mappers;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Rules;
using LocalFinance.Domain.Transactions;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Rules;

public sealed class CategorizationRuleService(
    ICategorizationRuleRepository rules,
    ICategoryRepository categories,
    ILedgerRepository ledgers,
    ITransactionRepository transactions,
    IUnitOfWork unitOfWork,
    CategorizationRuleApplier applier) : ICategorizationRuleService
{
    public async Task<IReadOnlyList<CategorizationRuleDto>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await rules.ListAsync(cancellationToken);
        return all
            .OrderBy(rule => rule.LedgerId)
            .ThenBy(rule => rule.Priority)
            .ThenBy(rule => rule.Name, StringComparer.OrdinalIgnoreCase)
            .Select(CategorizationRuleMapper.Map)
            .ToArray();
    }

    public async Task<OperationResult<CategorizationRuleDto>> CreateAsync(
        Guid ledgerId,
        string name,
        string matchPattern,
        Guid categoryId,
        int priority,
        CancellationToken cancellationToken)
    {
        var validationError = ValidateInput(name, matchPattern, priority);
        if (validationError is not null)
        {
            return OperationResult<CategorizationRuleDto>.Failure(validationError);
        }

        if (await ledgers.GetByIdAsync(ledgerId, cancellationToken) is null)
        {
            return OperationResult<CategorizationRuleDto>.Failure("ledger_not_found", "El ledger no existe.");
        }

        var category = await categories.GetByIdAsync(categoryId, cancellationToken);
        if (category is null || category.LedgerId != ledgerId)
        {
            return OperationResult<CategorizationRuleDto>.Failure("category_not_found", "La categoria no pertenece al ledger de la regla.");
        }

        var rule = CategorizationRule.Create(ledgerId, name, matchPattern, categoryId, priority);
        await rules.AddAsync(rule, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult<CategorizationRuleDto>.Success(CategorizationRuleMapper.Map(rule));
    }

    public async Task<OperationResult> SetActiveAsync(
        Guid ruleId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var rule = await rules.GetByIdAsync(ruleId, cancellationToken);
        if (rule is null)
        {
            return OperationResult.Failure("rule_not_found", "La regla no existe.");
        }

        rule.SetActive(isActive);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    public async Task<OperationResult<int>> ApplyRulesAsync(
        Guid ledgerId,
        CancellationToken cancellationToken)
    {
        if (await ledgers.GetByIdAsync(ledgerId, cancellationToken) is null)
        {
            return OperationResult<int>.Failure("ledger_not_found", "El ledger no existe.");
        }

        var ledgerRules = (await rules.ListAsync(cancellationToken))
            .Where(rule => rule.LedgerId == ledgerId && rule.IsActive)
            .ToArray();
        if (ledgerRules.Length == 0)
        {
            return OperationResult<int>.Success(0);
        }

        var allTransactions = await transactions.ListAsync(cancellationToken);
        var uncategorizedIds = allTransactions
            .Where(transaction => transaction.LedgerId == ledgerId
                && transaction.Kind == TransactionKind.Normal
                && transaction.CategoryId is null)
            .Select(transaction => transaction.Id)
            .ToArray();
        if (uncategorizedIds.Length == 0)
        {
            return OperationResult<int>.Success(0);
        }

        var trackedTransactions = await transactions.GetByIdsAsync(uncategorizedIds, cancellationToken);
        var applied = await applier.ApplyAsync(trackedTransactions, ledgerRules, cancellationToken);
        if (applied > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return OperationResult<int>.Success(applied);
    }

    private static OperationError? ValidateInput(string name, string matchPattern, int priority)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return new OperationError("rule_name_required", "El nombre de la regla es obligatorio.");
        }

        if (name.Trim().Length > CategorizationRule.MaxNameLength)
        {
            return new OperationError("rule_name_too_long", $"El nombre no puede superar {CategorizationRule.MaxNameLength} caracteres.");
        }

        if (string.IsNullOrWhiteSpace(matchPattern))
        {
            return new OperationError("rule_pattern_required", "El patron de la regla es obligatorio.");
        }

        if (matchPattern.Trim().Length > CategorizationRule.MaxPatternLength)
        {
            return new OperationError("rule_pattern_too_long", $"El patron no puede superar {CategorizationRule.MaxPatternLength} caracteres.");
        }

        return priority < 0
            ? new OperationError("rule_priority_invalid", "La prioridad no puede ser negativa.")
            : null;
    }
}
