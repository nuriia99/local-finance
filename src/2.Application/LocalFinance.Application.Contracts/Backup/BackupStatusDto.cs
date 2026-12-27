namespace LocalFinance.Application.Contracts.Backup;

public sealed record BackupStatusDto(
    long CurrentDataVersion,
    long? LastBackupDataVersion,
    DateTimeOffset? LastBackupAt,
    bool HasChanges,
    IReadOnlyList<BackupFileDto> Backups);
