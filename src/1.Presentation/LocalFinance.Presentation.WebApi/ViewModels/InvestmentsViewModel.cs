using LocalFinance.Application.Contracts.Investments;
using LocalFinance.Application.Contracts.Ledgers;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class InvestmentsViewModel
{
    public IReadOnlyList<InvestmentPortfolioDto> Portfolios { get; init; } = [];

    public IReadOnlyList<LedgerDto> Ledgers { get; init; } = [];
}
