namespace LocalFinance.Application.Contracts.Backup;

public sealed record BackupFileDto(string FileName, DateTimeOffset CreatedAt, long SizeBytes);
