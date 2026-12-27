using LocalFinance.Domain.Rules;

namespace LocalFinance.Domain.RepositoryContracts;

public interface ICategorizationRuleRepository
{
    Task<IReadOnlyList<CategorizationRule>> ListAsync(CancellationToken cancellationToken);

    Task<CategorizationRule?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(CategorizationRule rule, CancellationToken cancellationToken);
}
