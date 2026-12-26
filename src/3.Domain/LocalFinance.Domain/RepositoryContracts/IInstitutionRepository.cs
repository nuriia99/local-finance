using LocalFinance.Domain.Institutions;

namespace LocalFinance.Domain.RepositoryContracts;

public interface IInstitutionRepository
{
    Task<IReadOnlyList<Institution>> ListAsync(CancellationToken cancellationToken);

    Task<Institution?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Institution institution, CancellationToken cancellationToken);
}
