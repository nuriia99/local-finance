using LocalFinance.Application.Contracts.Backup;

namespace LocalFinance.Presentation.WebApi.ViewModels;

public sealed class BackupViewModel
{
    public required BackupStatusDto Status { get; init; }
}
