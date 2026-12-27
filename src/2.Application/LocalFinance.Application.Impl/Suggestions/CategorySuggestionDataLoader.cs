using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Suggestions;

public sealed class CategorySuggestionDataLoader(
    ICategoryRepository categories,
    ITransactionRepository transactions,
    ILedgerRepository ledgers)
{
    public async Task<CategorySuggestionData> LoadAsync(
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var allLedgers = await ledgers.ListAsync(cancellationToken);
        var allCategories = await categories.ListAsync(cancellationToken);
        var fromDate = today.AddMonths(-6);
        var candidates = (await transactions.ListAsync(cancellationToken))
            .Where(transaction => transaction.Kind == TransactionKind.Normal
                && transaction.AmountCents < 0
                && transaction.Date >= fromDate
                && transaction.Date <= today)
            .OrderByDescending(transaction => transaction.Date)
            .Take(500)
            .ToArray();

        return new CategorySuggestionData(
            allLedgers.ToDictionary(ledger => ledger.Id),
            allCategories
                .GroupBy(category => category.LedgerId)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(category => category.Name).ToHashSet(StringComparer.OrdinalIgnoreCase)),
            candidates);
    }
}
