using LocalFinance.Domain.Investments;

namespace LocalFinance.Domain.RepositoryContracts;

public interface IInvestmentValuationRepository
{
    Task<IReadOnlyList<InvestmentValuation>> ListAsync(CancellationToken cancellationToken);

    Task AddAsync(InvestmentValuation valuation, CancellationToken cancellationToken);
}
