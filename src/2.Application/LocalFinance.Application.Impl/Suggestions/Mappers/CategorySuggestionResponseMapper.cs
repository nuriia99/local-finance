using LocalFinance.Application.Contracts.Suggestions;
using LocalFinance.Domain.Categories;
using LocalFinance.Domain.Transactions;

namespace LocalFinance.Application.Impl.Suggestions.Mappers;

internal static class CategorySuggestionResponseMapper
{
    public static IReadOnlyList<CategorySuggestionDto> Map(
        CategorySuggestionData data,
        IReadOnlyList<CategorySuggestionProposal> proposals)
    {
        var candidatesById = data.Candidates.ToDictionary(transaction => transaction.Id);
        var suggestions = new List<CategorySuggestionDto>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var proposal in proposals)
        {
            if (!TryValidateProposal(proposal, data, candidatesById, seen, out var normalizedName, out var matched))
            {
                continue;
            }

            if (data.CategoriesByLedger.GetValueOrDefault(proposal.LedgerId)?.Contains(normalizedName) == true)
            {
                continue;
            }

            seen.Add($"{proposal.LedgerId:N}|{normalizedName}");
            suggestions.Add(new CategorySuggestionDto(
                proposal.LedgerId,
                data.Ledgers[proposal.LedgerId].Name,
                normalizedName,
                string.IsNullOrWhiteSpace(proposal.Reason) ? "Sugerencia del modelo local." : proposal.Reason.Trim(),
                matched.Sum(transaction => -transaction.AmountCents),
                matched
                    .OrderByDescending(transaction => transaction.Date)
                    .Take(5)
                    .Select(transaction => new CategorySuggestionSampleDto(
                        transaction.Id,
                        transaction.Date,
                        transaction.Description,
                        transaction.AmountCents))
                    .ToArray()));
        }

        return suggestions
            .OrderByDescending(suggestion => suggestion.TotalAmountCents)
            .ThenBy(suggestion => suggestion.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool TryValidateProposal(
        CategorySuggestionProposal proposal,
        CategorySuggestionData data,
        IReadOnlyDictionary<Guid, Transaction> candidatesById,
        HashSet<string> seen,
        out string normalizedName,
        out IReadOnlyList<Transaction> matched)
    {
        normalizedName = proposal.Name?.Trim() ?? string.Empty;
        matched = [];
        if (string.IsNullOrWhiteSpace(normalizedName)
            || normalizedName.Length > Category.MaxNameLength
            || !data.Ledgers.ContainsKey(proposal.LedgerId)
            || proposal.TransactionIds is null
            || seen.Contains($"{proposal.LedgerId:N}|{normalizedName}"))
        {
            return false;
        }

        var validTransactions = proposal.TransactionIds
            .Distinct()
            .Select(id => candidatesById.GetValueOrDefault(id))
            .Where(transaction => transaction is not null && transaction.LedgerId == proposal.LedgerId)
            .Select(transaction => transaction!)
            .ToArray();
        if (validTransactions.Length == 0)
        {
            return false;
        }

        matched = validTransactions;
        return true;
    }
}
