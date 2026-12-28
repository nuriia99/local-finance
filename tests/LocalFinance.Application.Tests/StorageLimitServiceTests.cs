using FluentAssertions;

using LocalFinance.Application.Contracts.Storage;
using LocalFinance.Application.Impl.Storage;
using LocalFinance.Domain.Storage;

using Xunit;

namespace LocalFinance.Application.Tests;

public sealed class StorageLimitServiceTests
{
    [Fact]
    public async Task Get_usage_should_map_domain_quota()
    {
        var service = new StorageLimitService(new StorageUsageProviderStub(StorageQuota.LimitBytes * 90 / 100));

        var usage = await service.GetUsageAsync(CancellationToken.None);

        usage.UsedBytes.Should().Be(StorageQuota.LimitBytes * 90 / 100);
        usage.LimitBytes.Should().Be(StorageQuota.LimitBytes);
        usage.UsedPercent.Should().Be(90);
        usage.IsWarning.Should().BeTrue();
        usage.IsBlocked.Should().BeFalse();
    }

    [Fact]
    public async Task Ensure_should_fail_when_limit_is_blocked()
    {
        var blocked = new StorageLimitService(new StorageUsageProviderStub(StorageQuota.LimitBytes));
        var allowed = new StorageLimitService(new StorageUsageProviderStub(0));

        var blockedResult = await blocked.EnsureImportOrBackupAllowedAsync(CancellationToken.None);
        var allowedResult = await allowed.EnsureImportOrBackupAllowedAsync(CancellationToken.None);

        blockedResult.Error!.Code.Should().Be("storage_limit_exceeded");
        allowedResult.IsSuccess.Should().BeTrue();
    }

    private sealed class StorageUsageProviderStub(long usedBytes) : IStorageUsageProvider
    {
        public Task<long> GetUsedBytesAsync(CancellationToken cancellationToken) =>
            Task.FromResult(usedBytes);
    }
}
