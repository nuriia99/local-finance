using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Storage;

public interface IStorageLimitService
{
    Task<StorageUsageDto> GetUsageAsync(CancellationToken cancellationToken);

    Task<OperationResult> EnsureCanWriteAsync(CancellationToken cancellationToken);
}
