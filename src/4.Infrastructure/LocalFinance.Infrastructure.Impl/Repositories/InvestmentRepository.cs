using LocalFinance.Domain.Investments;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class InvestmentRepository(LocalFinanceDbContext dbContext) : IInvestmentRepository
{
    public async Task<IReadOnlyList<Investment>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Investments.AsNoTracking().ToArrayAsync(cancellationToken);

    public Task<Investment?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Investments.FirstOrDefaultAsync(investment => investment.Id == id, cancellationToken);

    public async Task AddAsync(Investment investment, CancellationToken cancellationToken) =>
        await dbContext.Investments.AddAsync(investment, cancellationToken);
}
