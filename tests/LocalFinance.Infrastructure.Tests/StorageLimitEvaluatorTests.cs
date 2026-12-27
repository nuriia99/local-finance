using FluentAssertions;

using LocalFinance.Infrastructure.Impl.Storage;

using Xunit;

namespace LocalFinance.Infrastructure.Tests;

public sealed class StorageLimitEvaluatorTests
{
    [Fact]
    public void Should_warn_near_limit_and_block_at_limit()
    {
        var low = StorageLimitEvaluator.Evaluate(0);
        var nearLimit = StorageLimitEvaluator.Evaluate(StorageLimitEvaluator.LimitBytes * 90 / 100);
        var atLimit = StorageLimitEvaluator.Evaluate(StorageLimitEvaluator.LimitBytes);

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
