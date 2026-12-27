using LocalFinance.Application.Contracts.Backup;
using LocalFinance.Application.Contracts.Storage;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class BackupViewModel
{
    public required BackupStatusDto Status { get; init; }

    public StorageUsageDto? StorageUsage { get; init; }
}
