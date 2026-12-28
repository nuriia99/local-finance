using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Backup;

public interface IBackupService
{
    Task<BackupStatusDto> GetStatusAsync(CancellationToken cancellationToken);

    Task<OperationResult<BackupFileDto?>> CreateBackupAsync(CancellationToken cancellationToken);

    Task<OperationResult> RestoreAsync(string fileName, CancellationToken cancellationToken);
}
