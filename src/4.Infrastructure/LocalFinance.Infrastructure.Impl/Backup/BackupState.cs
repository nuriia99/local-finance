namespace LocalFinance.Infrastructure.Impl.Backup;

internal sealed record BackupState(
    DateTimeOffset LastBackupAt,
    long LastBackupDataVersion,
    string LastBackupFileName);
