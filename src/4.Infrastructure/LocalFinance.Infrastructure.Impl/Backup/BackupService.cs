using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using LocalFinance.Application.Contracts.Backup;
using LocalFinance.Infrastructure.Impl.Storage;
using LocalFinance.XCutting;

using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalFinance.Infrastructure.Impl.Backup;

public sealed class BackupService(
    IOptions<LocalStorageOptions> storageOptions,
    ILogger<BackupService> logger) : IBackupService
{
    private const string BackupExtension = ".lfbak";
    private const string StateFileName = "backup-state.json";
    private const string KeyFileName = "backup.key";
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("LFBK1");
    private static readonly byte[] OptionalEntropy = Encoding.UTF8.GetBytes("LocalFinance.Backup.v1");
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly LocalStorageOptions _storage = storageOptions.Value;

    private string BackupDirectory => Path.Combine(_storage.DataDirectory, "backups");

    private string KeyPath => Path.Combine(_storage.DataDirectory, "keys", KeyFileName);

    private string StatePath => Path.Combine(_storage.DataDirectory, StateFileName);

    public async Task<BackupStatusDto> GetStatusAsync(CancellationToken cancellationToken)
    {
        var currentVersion = await GetDataVersionAsync(cancellationToken);
        var state = ReadState();
        var backups = ListBackupFiles();
        var lastBackup = state is null
            ? null
            : backups.FirstOrDefault(backup => string.Equals(backup.FileName, state.LastBackupFileName, StringComparison.OrdinalIgnoreCase));

        return new BackupStatusDto(
            currentVersion,
            state?.LastBackupDataVersion,
            state?.LastBackupAt,
            lastBackup is null || state!.LastBackupDataVersion != currentVersion,
            backups);
    }

    public async Task<OperationResult<BackupFileDto?>> CreateBackupAsync(CancellationToken cancellationToken)
    {
        var snapshotPath = Path.Combine(_storage.DataDirectory, $"snapshot-{Guid.NewGuid():N}.db");
        try
        {
            var status = await GetStatusAsync(cancellationToken);
            if (!status.HasChanges)
            {
                return OperationResult<BackupFileDto?>.Success(null);
            }

            await CreateSnapshotAsync(snapshotPath, cancellationToken);
            var compressed = Compress(snapshotPath);
            var encrypted = Encrypt(compressed, GetOrCreateKey());
            Directory.CreateDirectory(BackupDirectory);

            var now = DateTimeOffset.UtcNow;
            var fileName = BuildFileName(now);
            var backupPath = Path.Combine(BackupDirectory, fileName);
            await File.WriteAllBytesAsync(backupPath, encrypted, cancellationToken);
            File.SetLastWriteTimeUtc(backupPath, now.UtcDateTime);

            WriteState(new BackupState(now, status.CurrentDataVersion, fileName));
            ApplyRetention();

            return OperationResult<BackupFileDto?>.Success(new BackupFileDto(fileName, now, encrypted.LongLength));
        }
        catch (Exception exception)
        {
            logger.LogError("Backup creation failed: {ErrorType}", exception.GetType().Name);
            return OperationResult<BackupFileDto?>.Failure("backup_failed", "No se pudo crear el backup.");
        }
        finally
        {
            TryDelete(snapshotPath);
        }
    }

    public async Task<OperationResult> RestoreAsync(string fileName, CancellationToken cancellationToken)
    {
        var restorePath = Path.Combine(_storage.DataDirectory, $"restore-{Guid.NewGuid():N}.db");
        try
        {
            if (!IsValidBackupFileName(fileName))
            {
                return OperationResult.Failure("backup_name_invalid", "El nombre del backup no es valido.");
            }

            var backupPath = Path.Combine(BackupDirectory, fileName);
            if (!File.Exists(backupPath))
            {
                return OperationResult.Failure("backup_not_found", "El backup no existe.");
            }

            var dbBytes = Decrypt(await File.ReadAllBytesAsync(backupPath, cancellationToken), GetOrCreateKey());
            await File.WriteAllBytesAsync(restorePath, Decompress(dbBytes), cancellationToken);
            if (!await IsSqliteDatabaseAsync(restorePath, cancellationToken))
            {
                return OperationResult.Failure("backup_invalid", "El backup no contiene una base SQLite valida.");
            }

            await CheckpointAsync(cancellationToken);
            if (File.Exists(_storage.DatabasePath))
            {
                File.Copy(_storage.DatabasePath, _storage.DatabasePath + ".pre-restore", overwrite: true);
            }

            SqliteConnection.ClearAllPools();
            TryDelete(_storage.DatabasePath + "-wal");
            TryDelete(_storage.DatabasePath + "-shm");
            File.Move(restorePath, _storage.DatabasePath, overwrite: true);

            return OperationResult.Success();
        }
        catch (Exception exception)
        {
            logger.LogError("Backup restore failed: {ErrorType}", exception.GetType().Name);
            return OperationResult.Failure("restore_failed", "No se pudo restaurar el backup.");
        }
        finally
        {
            TryDelete(restorePath);
        }
    }

    private async Task CreateSnapshotAsync(string snapshotPath, CancellationToken cancellationToken)
    {
        TryDelete(snapshotPath);
        await using var connection = new SqliteConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);

        await using (var checkpoint = connection.CreateCommand())
        {
            checkpoint.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
            await checkpoint.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.CommandText = $"VACUUM INTO '{snapshotPath.Replace("'", "''", StringComparison.Ordinal)}'";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task CheckpointAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<long> GetDataVersionAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """SELECT "Version" FROM "DataChangeState" WHERE "Id" = 1;""";
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    private async Task<bool> IsSqliteDatabaseAsync(string path, CancellationToken cancellationToken)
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

    private byte[] Compress(string path)
    {
        using var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        using (var input = File.OpenRead(path))
        {
            input.CopyTo(gzip);
        }

        return compressed.ToArray();
    }

    private static byte[] Decompress(byte[] data)
    {
        using var input = new MemoryStream(data);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        gzip.CopyTo(output);
        return output.ToArray();
    }

    private static byte[] Encrypt(byte[] plainBytes, byte[] key)
    {
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var cipher = new byte[plainBytes.Length];
        var tag = new byte[TagSize];
        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plainBytes, cipher, tag);

        var result = new byte[Magic.Length + NonceSize + TagSize + cipher.Length];
        Magic.CopyTo(result, 0);
        nonce.CopyTo(result, Magic.Length);
        tag.CopyTo(result, Magic.Length + NonceSize);
        cipher.CopyTo(result, Magic.Length + NonceSize + TagSize);
        return result;
    }

    private static byte[] Decrypt(byte[] encrypted, byte[] key)
    {
        if (encrypted.Length < Magic.Length + NonceSize + TagSize
            || !encrypted.AsSpan(0, Magic.Length).SequenceEqual(Magic))
        {
            throw new InvalidDataException("Backup format is invalid.");
        }

        var nonce = encrypted.AsSpan(Magic.Length, NonceSize);
        var tag = encrypted.AsSpan(Magic.Length + NonceSize, TagSize);
        var cipher = encrypted.AsSpan(Magic.Length + NonceSize + TagSize);
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(nonce, cipher, tag, plain);
        return plain;
    }

    private byte[] GetOrCreateKey()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Los backups cifrados con DPAPI solo estan soportados en Windows.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(KeyPath)!);
        if (File.Exists(KeyPath))
        {
            return ProtectedData.Unprotect(File.ReadAllBytes(KeyPath), OptionalEntropy, DataProtectionScope.CurrentUser);
        }

        var key = RandomNumberGenerator.GetBytes(32);
        var protectedKey = ProtectedData.Protect(key, OptionalEntropy, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(KeyPath, protectedKey);
        return key;
    }

    private IReadOnlyList<BackupFileDto> ListBackupFiles()
    {
        if (!Directory.Exists(BackupDirectory))
        {
            return [];
        }

        return Directory.EnumerateFiles(BackupDirectory, "*" + BackupExtension)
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

    private BackupState? ReadState()
    {
        if (!File.Exists(StatePath))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<BackupState>(File.ReadAllText(StatePath), JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private void WriteState(BackupState state)
    {
        Directory.CreateDirectory(_storage.DataDirectory);
        var tempPath = StatePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(state, JsonOptions));
        File.Move(tempPath, StatePath, overwrite: true);
    }

    private void ApplyRetention()
    {
        var backups = ListBackupFiles();
        var keep = BackupRetentionPolicy.SelectFilesToKeep(backups)
            .Select(backup => backup.FileName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var backup in backups.Where(backup => !keep.Contains(backup.FileName)))
        {
            TryDelete(Path.Combine(BackupDirectory, backup.FileName));
        }
    }

    private string GetConnectionString() =>
        new SqliteConnectionStringBuilder { DataSource = _storage.DatabasePath }.ToString();

    private static string BuildFileName(DateTimeOffset now) =>
        $"localfinance-{now:yyyyMMdd-HHmmssfff}{BackupExtension}";

    private static bool IsValidBackupFileName(string fileName) =>
        !string.IsNullOrWhiteSpace(fileName)
        && string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal)
        && fileName.EndsWith(BackupExtension, StringComparison.OrdinalIgnoreCase);

    private static void TryDelete(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private sealed record BackupState(DateTimeOffset LastBackupAt, long LastBackupDataVersion, string LastBackupFileName);
}
