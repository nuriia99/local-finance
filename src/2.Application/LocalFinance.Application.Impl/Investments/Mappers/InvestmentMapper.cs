using LocalFinance.Application.Contracts.Investments;
using LocalFinance.Domain.Investments;

namespace LocalFinance.Application.Impl.Investments.Mappers;

internal static class InvestmentMapper
{
    public static InvestmentDto Map(Investment investment, InvestmentValuation? latestValuation) =>
        new(
            investment.Id,
            investment.LedgerId,
            investment.Kind,
            investment.Name,
            latestValuation?.ValueCents,
            latestValuation?.Date);
}
