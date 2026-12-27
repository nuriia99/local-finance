using LocalFinance.Application.Contracts.Storage;
using LocalFinance.XCutting;

using Microsoft.Extensions.Options;

namespace LocalFinance.Infrastructure.Impl.Storage;

public sealed class StorageLimitService(IOptions<LocalStorageOptions> storageOptions) : IStorageLimitService
{
    private const long BytesPerGigabyte = 1024L * 1024 * 1024;

    public Task<StorageUsageDto> GetUsageAsync(CancellationToken cancellationToken)
    {
        var usedBytes = CalculateDirectorySize(storageOptions.Value.DataDirectory);
        return Task.FromResult(StorageLimitEvaluator.Evaluate(usedBytes));
    }

    public async Task<OperationResult> EnsureCanWriteAsync(CancellationToken cancellationToken)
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

    private static long CalculateDirectorySize(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return 0;
        }

        long total = 0;
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true
        };
        try
        {
            foreach (var file in Directory.EnumerateFiles(directory, "*", options))
            {
                try
                {
                    total += new FileInfo(file).Length;
                }
                catch (IOException)
                {
                }
            }
        }
        catch (IOException)
        {
        }

        return total;
    }
}
