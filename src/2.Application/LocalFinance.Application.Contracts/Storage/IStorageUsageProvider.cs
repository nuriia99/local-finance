namespace LocalFinance.Application.Contracts.Storage;

public interface IStorageUsageProvider
{
    Task<long> GetUsedBytesAsync(CancellationToken cancellationToken);
}
