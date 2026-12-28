namespace LocalFinance.Domain.RepositoryContracts;

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
