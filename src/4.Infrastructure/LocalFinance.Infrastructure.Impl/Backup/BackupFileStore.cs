using LocalFinance.Application.Contracts.Backup;

namespace LocalFinance.Infrastructure.Impl.Backup;

internal sealed class BackupFileStore(BackupPaths paths)
{
    private const string BackupExtension = ".lfbak";

    public IReadOnlyList<BackupFileDto> List()
    {
        if (!Directory.Exists(paths.BackupDirectory))
        {
            return [];
        }

        return Directory.EnumerateFiles(paths.BackupDirectory, "*" + BackupExtension)
            .Select(path =>
            {
                var info = new FileInfo(path);
                return new BackupFileDto(
                    info.Name,
                    new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero),
                    info.Length);
            })
            .OrderByDescending(backup => backup.CreatedAt)
            .ToArray();
    }

    public async Task WriteAsync(
        string fileName,
        byte[] content,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(paths.BackupDirectory);
        var backupPath = Path.Combine(paths.BackupDirectory, fileName);
        await File.WriteAllBytesAsync(backupPath, content, cancellationToken);
        File.SetLastWriteTimeUtc(backupPath, createdAt.UtcDateTime);
    }

    public Task<byte[]> ReadAsync(string fileName, CancellationToken cancellationToken) =>
        File.ReadAllBytesAsync(Path.Combine(paths.BackupDirectory, fileName), cancellationToken);

    public bool Exists(string fileName) =>
        File.Exists(Path.Combine(paths.BackupDirectory, fileName));

    public static bool IsValidFileName(string fileName) =>
        !string.IsNullOrWhiteSpace(fileName)
        && string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal)
        && fileName.EndsWith(BackupExtension, StringComparison.OrdinalIgnoreCase);

    public static string BuildFileName(DateTimeOffset now) =>
        $"localfinance-{now:yyyyMMdd-HHmmssfff}{BackupExtension}";

    public void ApplyRetention()
    {
        var backups = List();
        var keep = BackupRetentionPolicy.SelectFilesToKeep(backups)
            .Select(backup => backup.FileName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var backup in backups.Where(backup => !keep.Contains(backup.FileName)))
        {
            DeleteIfExists(Path.Combine(paths.BackupDirectory, backup.FileName));
        }
    }

    public static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
