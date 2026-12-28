using LocalFinance.Application.Contracts.Storage;
using LocalFinance.Domain.Storage;
using LocalFinance.XCutting;

namespace LocalFinance.Application.Impl.Storage;

public sealed class StorageLimitService(IStorageUsageProvider usageProvider) : IStorageLimitService
{
    private const long BytesPerGigabyte = 1024L * 1024 * 1024;

    public async Task<StorageUsageDto> GetUsageAsync(CancellationToken cancellationToken)
    {
        var usedBytes = await usageProvider.GetUsedBytesAsync(cancellationToken);
        var status = StorageQuota.Evaluate(usedBytes);
        return new StorageUsageDto(
            status.UsedBytes,
            status.LimitBytes,
            status.UsedPercent,
            status.IsWarning,
            status.IsBlocked);
    }

    public async Task<OperationResult> EnsureImportOrBackupAllowedAsync(CancellationToken cancellationToken)
    {
        var usage = await GetUsageAsync(cancellationToken);
        if (!usage.IsBlocked)
        {
            return OperationResult.Success();
        }

        var limitGigabytes = usage.LimitBytes / BytesPerGigabyte;
        return OperationResult.Failure(
            "storage_limit_exceeded",
            $"Se ha alcanzado el limite de {limitGigabytes} GB de datos. Limpia backups o datos antiguos antes de continuar.");
    }
}
