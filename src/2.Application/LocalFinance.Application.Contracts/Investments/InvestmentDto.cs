using LocalFinance.Domain.Investments;

namespace LocalFinance.Application.Contracts.Investments;

public sealed record InvestmentDto(
    Guid Id,
    Guid LedgerId,
    InvestmentKind Kind,
    string Name,
    long? LatestValueCents,
    DateOnly? LatestValuationDate);
