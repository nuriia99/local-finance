using LocalFinance.Domain.Investments;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Investments;

public interface IInvestmentService
{
    Task<IReadOnlyList<InvestmentPortfolioDto>> ListPortfoliosAsync(CancellationToken cancellationToken);

    Task<OperationResult<InvestmentDto>> CreateAsync(
        Guid ledgerId,
        string name,
        InvestmentKind kind,
        CancellationToken cancellationToken);

    Task<OperationResult<InvestmentDto>> AddValuationAsync(
        Guid investmentId,
        DateOnly date,
        long valueCents,
        DateOnly today,
        CancellationToken cancellationToken);
}
