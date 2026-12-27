namespace LocalFinance.Application.Contracts.Storage;

public sealed record StorageUsageDto(
    long UsedBytes,
    long LimitBytes,
    int UsedPercent,
    bool IsWarning,
    bool IsBlocked);
