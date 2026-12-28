using FluentAssertions;

using LocalFinance.Infrastructure.Impl.Storage;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Xunit;

namespace LocalFinance.Infrastructure.Tests;

public sealed class DirectoryStorageUsageProviderTests
{
    [Fact]
    public async Task Should_sum_all_files_including_hidden_ones()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"lf-storage-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(directory, "a.bin"), new byte[100], CancellationToken.None);
            var nested = Path.Combine(directory, "backups");
            Directory.CreateDirectory(nested);
            await File.WriteAllBytesAsync(Path.Combine(nested, "b.bin"), new byte[250], CancellationToken.None);
            var hiddenPath = Path.Combine(directory, "hidden.bin");
            await File.WriteAllBytesAsync(hiddenPath, new byte[30], CancellationToken.None);
            File.SetAttributes(hiddenPath, File.GetAttributes(hiddenPath) | FileAttributes.Hidden);
            var provider = new DirectoryStorageUsageProvider(
                Options.Create(new LocalStorageOptions
                {
                    DataDirectory = directory,
                    DatabasePath = Path.Combine(directory, "localfinance.db")
                }),
                NullLogger<DirectoryStorageUsageProvider>.Instance);

            var usedBytes = await provider.GetUsedBytesAsync(CancellationToken.None);

            usedBytes.Should().Be(380);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Should_return_zero_when_directory_does_not_exist_and_respect_cancellation()
    {
        var provider = new DirectoryStorageUsageProvider(
            Options.Create(new LocalStorageOptions
            {
                DataDirectory = Path.Combine(Path.GetTempPath(), $"lf-missing-{Guid.NewGuid():N}"),
                DatabasePath = string.Empty
            }),
            NullLogger<DirectoryStorageUsageProvider>.Instance);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var usedBytes = await provider.GetUsedBytesAsync(CancellationToken.None);
        var canceled = () => provider.GetUsedBytesAsync(cancellation.Token);

        usedBytes.Should().Be(0);
        await canceled.Should().ThrowAsync<OperationCanceledException>();
    }
}
