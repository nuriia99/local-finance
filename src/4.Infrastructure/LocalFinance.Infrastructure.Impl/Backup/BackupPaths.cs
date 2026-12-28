using LocalFinance.Infrastructure.Impl.Storage;

namespace LocalFinance.Infrastructure.Impl.Backup;

internal sealed class BackupPaths
{
    private const string KeyFileName = "backup.key";
    private const string StateFileName = "backup-state.json";

    public BackupPaths(LocalStorageOptions storage)
    {
        DataDirectory = storage.DataDirectory;
        DatabasePath = storage.DatabasePath;
    }

    public string DataDirectory { get; }

    public string DatabasePath { get; }

    public string BackupDirectory => Path.Combine(DataDirectory, "backups");

    public string KeyPath => Path.Combine(DataDirectory, "keys", KeyFileName);

    public string StatePath => Path.Combine(DataDirectory, StateFileName);

    public string NextSnapshotPath() => Path.Combine(DataDirectory, $"snapshot-{Guid.NewGuid():N}.db");

    public string NextRestorePath() => Path.Combine(DataDirectory, $"restore-{Guid.NewGuid():N}.db");
}
