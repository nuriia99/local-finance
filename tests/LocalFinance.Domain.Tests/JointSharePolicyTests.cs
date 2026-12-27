using FluentAssertions;

using LocalFinance.Domain.Ledgers;

using Xunit;

namespace LocalFinance.Domain.Tests;

public sealed class JointSharePolicyTests
{
    private static readonly Guid FirstMember = Guid.NewGuid();
    private static readonly Guid SecondMember = Guid.NewGuid();

    [Fact]
    public void Valid_50_50_shares_should_pass()
    {
        var result = JointSharePolicy.ValidateNewShares(
            [FirstMember, SecondMember],
            new Dictionary<Guid, int> { [FirstMember] = 5000, [SecondMember] = 5000 });

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Shares_not_summing_100_should_fail()
    {
        var result = JointSharePolicy.ValidateNewShares(
            [FirstMember, SecondMember],
            new Dictionary<Guid, int> { [FirstMember] = 4000, [SecondMember] = 5000 });

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("joint_shares_sum_invalid");
    }

    [Fact]
    public void Duplicate_members_should_fail()
    {
        var result = JointSharePolicy.ValidateNewShares(
            [FirstMember, FirstMember],
            new Dictionary<Guid, int> { [FirstMember] = 5000 });

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("joint_members_invalid");
    }

    [Fact]
    public void Past_effective_date_should_fail()
    {
        var today = new DateOnly(2026, 12, 26);
        var result = JointSharePolicy.ValidateEffectiveDate([], today.AddDays(-1), today);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("joint_share_date_in_past");
    }

    [Fact]
    public void Duplicate_effective_date_should_fail()
    {
        var today = new DateOnly(2026, 12, 26);
        var history = new[] { new JointShare(Guid.NewGuid(), Guid.NewGuid(), FirstMember, 5000, today, DateTimeOffset.UtcNow) };

        var result = JointSharePolicy.ValidateEffectiveDate(history, today, today);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("joint_share_date_duplicate");
    }

    [Fact]
    public void Allocate_should_apply_basis_points_with_rounding()
    {
        JointSharePolicy.Allocate(35000, 4000).Should().Be(14000);
        JointSharePolicy.Allocate(101, 5000).Should().Be(51);
    }

    [Fact]
    public void Resolve_share_should_use_latest_valid_from()
    {
        var ledgerId = Guid.NewGuid();
        var today = new DateOnly(2026, 12, 26);
        var history = new[]
        {
            new JointShare(Guid.NewGuid(), ledgerId, FirstMember, 5000, today.AddMonths(-1), DateTimeOffset.UtcNow),
            new JointShare(Guid.NewGuid(), ledgerId, FirstMember, 4000, today, DateTimeOffset.UtcNow),
            new JointShare(Guid.NewGuid(), ledgerId, FirstMember, 3000, today.AddMonths(1), DateTimeOffset.UtcNow)
        };

        JointSharePolicy.ResolveShareBasisPoints(history, FirstMember, today).Should().Be(4000);
    }
}
