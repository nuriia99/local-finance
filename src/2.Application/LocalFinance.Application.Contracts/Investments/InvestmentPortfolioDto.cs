namespace LocalFinance.Application.Contracts.Investments;

public sealed record InvestmentPortfolioDto(
    Guid LedgerId,
    string LedgerName,
    long ContributedCents,
    long CurrentValueCents,
    long GainCents,
    IReadOnlyList<InvestmentDto> Investments);
