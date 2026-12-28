using LocalFinance.Domain.Institutions;
using LocalFinance.Domain.RepositoryContracts;
using LocalFinance.Infrastructure.Impl.Persistence;

using Microsoft.EntityFrameworkCore;

namespace LocalFinance.Infrastructure.Impl.Repositories;

public sealed class InstitutionRepository(LocalFinanceDbContext dbContext) : IInstitutionRepository
{
    public async Task<IReadOnlyList<Institution>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.Institutions.AsNoTracking().ToArrayAsync(cancellationToken);

    public Task<Institution?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Institutions.FirstOrDefaultAsync(institution => institution.Id == id, cancellationToken);

    public async Task AddAsync(Institution institution, CancellationToken cancellationToken) =>
        await dbContext.Institutions.AddAsync(institution, cancellationToken);
}
