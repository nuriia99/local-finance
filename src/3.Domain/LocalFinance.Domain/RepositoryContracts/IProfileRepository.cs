using LocalFinance.Domain.Profiles;

namespace LocalFinance.Domain.RepositoryContracts;

public interface IProfileRepository
{
    Task<IReadOnlyList<Profile>> ListAsync(CancellationToken cancellationToken);

    Task<Profile?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken);

    Task AddAsync(Profile profile, CancellationToken cancellationToken);

    void Remove(Profile profile);
}
