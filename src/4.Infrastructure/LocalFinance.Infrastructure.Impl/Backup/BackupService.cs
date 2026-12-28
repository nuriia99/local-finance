using LocalFinance.Application.Contracts.Backup;
using LocalFinance.Application.Contracts.Storage;
using LocalFinance.XCutting;

using Microsoft.Extensions.Logging;

namespace LocalFinance.Infrastructure.Impl.Backup;

internal sealed class BackupService(
    BackupPaths paths,
    BackupFileStore fileStore,
    BackupStateStore stateStore,
    BackupKeyStore keyStore,
    SqliteBackupDatabase database,
    IStorageLimitService storageLimit,
    ILogger<BackupService> logger) : IBackupService
{
    public async Task<BackupStatusDto> GetStatusAsync(CancellationToken cancellationToken)
    {
        var currentVersion = await database.GetDataVersionAsync(cancellationToken);
        var state = stateStore.Read();
        var backups = fileStore.List();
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
        var snapshotPath = paths.NextSnapshotPath();
        try
        {
            var status = await GetStatusAsync(cancellationToken);
            if (!status.HasChanges)
            {
                return OperationResult<BackupFileDto?>.Success(null);
            }

            var storageResult = await storageLimit.EnsureImportOrBackupAllowedAsync(cancellationToken);
            if (storageResult.IsFailure)
            {
                return OperationResult<BackupFileDto?>.Failure(storageResult.Error!);
            }

            await database.CreateSnapshotAsync(snapshotPath, cancellationToken);
            var compressed = BackupCompression.CompressFile(snapshotPath);
            var encrypted = BackupCipher.Encrypt(compressed, keyStore.GetOrCreateKey());
            var now = DateTimeOffset.UtcNow;
            var fileName = BackupFileStore.BuildFileName(now);
            await fileStore.WriteAsync(fileName, encrypted, now, cancellationToken);

            stateStore.Write(new BackupState(now, status.CurrentDataVersion, fileName));
            fileStore.ApplyRetention();

            return OperationResult<BackupFileDto?>.Success(new BackupFileDto(fileName, now, encrypted.LongLength));
        }
        catch (Exception exception)
        {
            logger.LogError("Backup creation failed: {ErrorType}", exception.GetType().Name);
            return OperationResult<BackupFileDto?>.Failure("backup_failed", "No se pudo crear el backup.");
        }
        finally
        {
            BackupFileStore.DeleteIfExists(snapshotPath);
        }
    }

    public async Task<OperationResult> RestoreAsync(string fileName, CancellationToken cancellationToken)
    {
        var restorePath = paths.NextRestorePath();
        try
        {
            if (!BackupFileStore.IsValidFileName(fileName))
            {
                return OperationResult.Failure("backup_name_invalid", "El nombre del backup no es valido.");
            }

            if (!fileStore.Exists(fileName))
            {
                return OperationResult.Failure("backup_not_found", "El backup no existe.");
            }

            var encrypted = await fileStore.ReadAsync(fileName, cancellationToken);
            var databaseBytes = BackupCipher.Decrypt(encrypted, keyStore.GetOrCreateKey());
            await File.WriteAllBytesAsync(restorePath, BackupCompression.Decompress(databaseBytes), cancellationToken);
            if (!await database.IsValidDatabaseAsync(restorePath, cancellationToken))
            {
                return OperationResult.Failure("backup_invalid", "El backup no contiene una base SQLite valida.");
            }

            await database.ReplaceWithAsync(restorePath, cancellationToken);
            return OperationResult.Success();
        }
        catch (Exception exception)
        {
            logger.LogError("Backup restore failed: {ErrorType}", exception.GetType().Name);
            return OperationResult.Failure("restore_failed", "No se pudo restaurar el backup.");
        }
        finally
        {
            BackupFileStore.DeleteIfExists(restorePath);
        }
    }
}
