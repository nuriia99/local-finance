using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Domain.Rules;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class CategorizationRuleRepository(LocalFinanceDbContext dbContext) : ICategorizationRuleRepository
{
    public async Task<IReadOnlyList<CategorizationRule>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.CategorizationRules.ToArrayAsync(cancellationToken);

    public Task<CategorizationRule?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.CategorizationRules.FirstOrDefaultAsync(rule => rule.Id == id, cancellationToken);

    public async Task AddAsync(CategorizationRule rule, CancellationToken cancellationToken) =>
        await dbContext.CategorizationRules.AddAsync(rule, cancellationToken);
}
