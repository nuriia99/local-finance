using LocalFinance.Domain.Rules;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Rules;

public sealed class CategorizationRuleApplier(RuleMatchRecorder recorder)
{
    public async Task<int> ApplyAsync(
        IReadOnlyCollection<Transaction> transactions,
        IReadOnlyCollection<CategorizationRule> rules,
        CancellationToken cancellationToken)
    {
        var applied = 0;
        foreach (var transaction in transactions)
        {
            if (transaction.Kind != TransactionKind.Normal || transaction.CategoryId is not null)
            {
                continue;
            }

            var ledgerRules = rules.Where(rule => rule.LedgerId == transaction.LedgerId);
            var rule = CategorizationRuleMatcher.FindMatch(ledgerRules, transaction.Description);
            if (rule is null)
            {
                continue;
            }

            transaction.ApplyRuleCategory(rule.CategoryId, rule.Id);
            await recorder.RecordMatchAsync(rule, transaction.Date, cancellationToken);
            applied++;
        }

        return applied;
    }
}
