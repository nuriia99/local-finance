using LocalFinance.Application.Contracts.Suggestions;

namespace LocalFinance.Application.Impl.Suggestions.Mappers;

internal static class CategorySuggestionRequestMapper
{
    public static CategorySuggestionRequest Map(CategorySuggestionData data) =>
        new(data.Candidates
            .Select(transaction => new CategorySuggestionTransaction(
                transaction.Id,
                transaction.LedgerId,
                data.Ledgers.GetValueOrDefault(transaction.LedgerId)?.Name ?? "Desconocido",
                transaction.Date,
                transaction.Description,
                transaction.AmountCents))
            .ToArray());
}
