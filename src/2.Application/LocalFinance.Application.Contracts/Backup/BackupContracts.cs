using LocalFinance.XCutting;

namespace LocalFinance.Application.Contracts.Backup;

public sealed record BackupFileDto(string FileName, DateTimeOffset CreatedAt, long SizeBytes);

public sealed record BackupStatusDto(
    long CurrentDataVersion,
    long? LastBackupDataVersion,
    DateTimeOffset? LastBackupAt,
    bool HasChanges,
    IReadOnlyList<BackupFileDto> Backups);

public interface IBackupService
{
    Task<BackupStatusDto> GetStatusAsync(CancellationToken cancellationToken);

    Task<OperationResult<BackupFileDto?>> CreateBackupAsync(CancellationToken cancellationToken);

    Task<OperationResult> RestoreAsync(string fileName, CancellationToken cancellationToken);
}
