using LocalFinance.Application.Contracts.Finance;
using LocalFinance.Application.Contracts.Ledgers;
using LocalFinance.Application.Contracts.Rules;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class RulesViewModel
{
    public IReadOnlyList<CategorizationRuleDto> Rules { get; init; } = [];

    public IReadOnlyList<LedgerDto> Ledgers { get; init; } = [];

    public IReadOnlyList<CategoryDto> Categories { get; init; } = [];
}
