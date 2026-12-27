using LocalFinance.Domain.Ledgers;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Suggestions;

public sealed record CategorySuggestionData(
    IReadOnlyDictionary<Guid, Ledger> Ledgers,
    IReadOnlyDictionary<Guid, HashSet<string>> CategoriesByLedger,
    IReadOnlyList<Transaction> Candidates);
