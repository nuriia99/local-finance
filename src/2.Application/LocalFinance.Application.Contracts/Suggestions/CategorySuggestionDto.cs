namespace LocalFinance.Application.Contracts.Suggestions;

public sealed record CategorySuggestionDto(
    Guid LedgerId,
    string LedgerName,
    string Name,
    string Reason,
    long TotalAmountCents,
    IReadOnlyList<CategorySuggestionSampleDto> Samples);
