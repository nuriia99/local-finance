using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class ProfileRepository(LocalFinanceDbContext dbContext) : IProfileRepository
{
    public async Task<IReadOnlyList<Profile>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Profiles.AsNoTracking().ToArrayAsync(cancellationToken);

    public Task<Profile?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Profiles.FirstOrDefaultAsync(profile => profile.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken)
    {
        var normalized = name.Trim().ToLower();
        return dbContext.Profiles.AnyAsync(profile => profile.Name.ToLower() == normalized, cancellationToken);
    }

    public async Task AddAsync(Profile profile, CancellationToken cancellationToken) =>
        await dbContext.Profiles.AddAsync(profile, cancellationToken);

    public void Remove(Profile profile) => dbContext.Profiles.Remove(profile);
}
