using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Suggestions;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class CategoriesViewModel
{
    public IReadOnlyList<CategoryRowViewModel> Categories { get; init; } = [];

    public IReadOnlyList<LedgerDto> Ledgers { get; init; } = [];

    public IReadOnlyList<CategorySuggestionDto> Suggestions { get; init; } = [];

    public string? SuggestionError { get; init; }
}
