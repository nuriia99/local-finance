using System.IO.Enumeration;

using LocalFinance.Application.Contracts.Storage;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LocalFinance.Infrastructure.Impl.Storage;

public sealed class DirectoryStorageUsageProvider(
    IOptions<LocalStorageOptions> storageOptions,
    ILogger<DirectoryStorageUsageProvider> logger) : IStorageUsageProvider
{
    private static readonly EnumerationOptions EnumerationOptions = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        ReturnSpecialDirectories = false,
        AttributesToSkip = FileAttributes.ReparsePoint
    };

    public Task<long> GetUsedBytesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var directory = storageOptions.Value.DataDirectory;
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return Task.FromResult(0L);
        }

        var totalBytes = SumFileLengths(directory, cancellationToken);
        return Task.FromResult(totalBytes);
    }

    private long SumFileLengths(string directory, CancellationToken cancellationToken)
    {
        long totalBytes = 0;
        try
        {
            foreach (var length in EnumerateFileLengths(directory, cancellationToken))
            {
                totalBytes += length;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("Storage usage could not be fully read: {ErrorType}", exception.GetType().Name);
        }

        return totalBytes;
    }

    private static IEnumerable<long> EnumerateFileLengths(string directory, CancellationToken cancellationToken)
    {
        var files = new FileSystemEnumerable<long>(
            directory,
            (ref FileSystemEntry entry) => entry.Length,
            EnumerationOptions)
        {
            ShouldIncludePredicate = (ref FileSystemEntry entry) => !entry.IsDirectory
        };

        foreach (var length in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return length;
        }
    }
}
