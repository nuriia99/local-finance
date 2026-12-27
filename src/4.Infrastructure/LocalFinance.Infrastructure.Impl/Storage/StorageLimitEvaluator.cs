using LocalFinance.Application.Contracts.Storage;

namespace LocalFinance.Infrastructure.Impl.Storage;

internal static class StorageLimitEvaluator
{
    public const long LimitBytes = 5L * 1024 * 1024 * 1024;
    public const int WarningThresholdPercent = 90;

    public static StorageUsageDto Evaluate(long usedBytes)
    {
        var used = Math.Max(0, usedBytes);
        var percent = used >= LimitBytes
            ? 100
            : (int)Math.Floor(used * 100m / LimitBytes);
        var isBlocked = used >= LimitBytes;
        var isWarning = isBlocked || used * 100m >= LimitBytes * WarningThresholdPercent;
        return new StorageUsageDto(used, LimitBytes, percent, isWarning, isBlocked);
    }
}
