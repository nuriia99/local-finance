using FluentAssertions;

using LocalFinance.Domain.Profiles;
using LocalFinance.Domain.Transactions;

using Xunit;

namespace LocalFinance.Domain.Tests;

public sealed class CoreEntityTests
{
    [Fact]
    public void Expense_should_store_negative_amount()
    {
        var transaction = Transaction.CreateExpense(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 26), "Compra", 1234, null);

        transaction.AmountCents.Should().Be(-1234);
        transaction.Kind.Should().Be(TransactionKind.Normal);
    }

    [Fact]
    public void Income_should_store_positive_amount()
    {
        var transaction = Transaction.CreateIncome(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 26), "Nomina", 200000);

        transaction.AmountCents.Should().Be(200000);
    }

    [Fact]
    public void Zero_amount_should_throw()
    {
        Action act = () => Transaction.CreateExpense(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 26), "Compra", 0, null);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Transfer_leg_should_keep_group_and_kind()
    {
        var groupId = Guid.NewGuid();

        var transaction = Transaction.CreateTransferLeg(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateOnly(2026, 12, 26),
            "Aportacion",
            -10000,
            groupId,
            TransferKind.JointContribution);

        transaction.Kind.Should().Be(TransactionKind.Transfer);
        transaction.TransferGroupId.Should().Be(groupId);
        transaction.TransferKind.Should().Be(TransferKind.JointContribution);
    }

    [Fact]
    public void Profile_should_trim_name_and_keep_kind()
    {
        var profile = Profile.CreateReal("  Personal  ");

        profile.Name.Should().Be("Personal");
        profile.Kind.Should().Be(ProfileKind.Real);
    }

    [Fact]
    public void Demo_profile_should_be_demo()
    {
        Profile.CreateDemo().Kind.Should().Be(ProfileKind.Demo);
    }
}
