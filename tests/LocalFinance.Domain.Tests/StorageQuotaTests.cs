using FluentAssertions;

using LocalFinance.Domain.Storage;

using Xunit;

namespace LocalFinance.Domain.Tests;

public sealed class StorageQuotaTests
{
    [Fact]
    public void Should_warn_near_limit_and_block_at_limit()
    {
        var low = StorageQuota.Evaluate(0);
        var nearLimit = StorageQuota.Evaluate(StorageQuota.LimitBytes * 90 / 100);
        var atLimit = StorageQuota.Evaluate(StorageQuota.LimitBytes);

        low.IsWarning.Should().BeFalse();
        low.IsBlocked.Should().BeFalse();
        nearLimit.IsWarning.Should().BeTrue();
        nearLimit.IsBlocked.Should().BeFalse();
        nearLimit.UsedPercent.Should().Be(90);
        atLimit.IsWarning.Should().BeTrue();
        atLimit.IsBlocked.Should().BeTrue();
        atLimit.UsedPercent.Should().Be(100);
    }
}
