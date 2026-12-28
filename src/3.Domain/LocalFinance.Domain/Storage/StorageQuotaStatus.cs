namespace LocalFinance.Domain.Storage;

public sealed record StorageQuotaStatus(
    long UsedBytes,
    long LimitBytes,
    int UsedPercent,
    bool IsWarning,
    bool IsBlocked);
