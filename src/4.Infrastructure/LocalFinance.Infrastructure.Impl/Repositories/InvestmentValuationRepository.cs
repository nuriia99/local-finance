using LocalFinance.Domain.Investments;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class InvestmentValuationRepository(LocalFinanceDbContext dbContext) : IInvestmentValuationRepository
{
    public async Task<IReadOnlyList<InvestmentValuation>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.InvestmentValuations.AsNoTracking().ToArrayAsync(cancellationToken);

    public async Task AddAsync(InvestmentValuation valuation, CancellationToken cancellationToken) =>
        await dbContext.InvestmentValuations.AddAsync(valuation, cancellationToken);
}
