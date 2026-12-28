using LocalFinance.Domain.Investments;

namespace LocalFinance.Domain.RepositoryContracts;

public interface IInvestmentRepository
{
    Task<IReadOnlyList<Investment>> ListAsync(CancellationToken cancellationToken);

    Task<Investment?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Investment investment, CancellationToken cancellationToken);
}
