using FluentAssertions;

using LocalFinance.Infrastructure.Impl.Storage;

using Microsoft.Extensions.Options;

using Xunit;

namespace LocalFinance.Infrastructure.Tests;

public sealed class StorageLimitServiceTests
{
    [Fact]
    public async Task Should_sum_file_sizes_in_data_directory()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"lf-storage-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(directory, "a.bin"), new byte[100], CancellationToken.None);
            var nested = Path.Combine(directory, "backups");
            Directory.CreateDirectory(nested);
            await File.WriteAllBytesAsync(Path.Combine(nested, "b.bin"), new byte[250], CancellationToken.None);
            var service = new StorageLimitService(Options.Create(new LocalStorageOptions
            {
                DataDirectory = directory,
                DatabasePath = Path.Combine(directory, "localfinance.db")
            }));

            var usage = await service.GetUsageAsync(CancellationToken.None);
            var canWrite = await service.EnsureCanWriteAsync(CancellationToken.None);

            usage.UsedBytes.Should().Be(350);
            usage.LimitBytes.Should().Be(5L * 1024 * 1024 * 1024);
            usage.IsBlocked.Should().BeFalse();
            canWrite.IsSuccess.Should().BeTrue();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
