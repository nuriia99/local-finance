using System.Globalization;
using System.Text;

using Microsoft.Data.Sqlite;

namespace LocalFinance.Infrastructure.Impl.Backup;

internal sealed class SqliteBackupDatabase(BackupPaths paths)
{
    public async Task<long> GetDataVersionAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """SELECT "Version" FROM "DataChangeState" WHERE "Id" = 1;""";
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    public async Task CreateSnapshotAsync(string snapshotPath, CancellationToken cancellationToken)
    {
        BackupFileStore.DeleteIfExists(snapshotPath);
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await CheckpointAsync(connection, cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = $"VACUUM INTO '{snapshotPath.Replace("'", "''", StringComparison.Ordinal)}'";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> IsValidDatabaseAsync(string path, CancellationToken cancellationToken)
    {
        var header = new byte[16];
        await using (var stream = File.OpenRead(path))
        {
            if (await stream.ReadAsync(header.AsMemory(), cancellationToken) != header.Length)
            {
                return false;
            }
        }

        var expectedHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");
        if (!header.AsSpan().SequenceEqual(expectedHeader))
        {
            return false;
        }

        await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString());
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA integrity_check;";
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return string.Equals(result as string, "ok", StringComparison.OrdinalIgnoreCase);
    }

    public async Task ReplaceWithAsync(string restorePath, CancellationToken cancellationToken)
    {
        await using (var connection = await OpenConnectionAsync(cancellationToken))
        {
            await CheckpointAsync(connection, cancellationToken);
        }

        if (File.Exists(paths.DatabasePath))
        {
            File.Copy(paths.DatabasePath, paths.DatabasePath + ".pre-restore", overwrite: true);
        }

        SqliteConnection.ClearAllPools();
        BackupFileStore.DeleteIfExists(paths.DatabasePath + "-wal");
        BackupFileStore.DeleteIfExists(paths.DatabasePath + "-shm");
        File.Move(restorePath, paths.DatabasePath, overwrite: true);
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder { DataSource = paths.DatabasePath }.ToString();
        var connection = new SqliteConnection(connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private static async Task CheckpointAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
