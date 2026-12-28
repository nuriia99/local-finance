using FluentAssertions;

using LocalFinance.Domain.Investments;

using Xunit;

namespace LocalFinance.Domain.Tests;

public sealed class InvestmentTests
{
    [Fact]
    public void Investment_should_validate_name()
    {
        var investment = Investment.Create(Guid.NewGuid(), " Fondo indexado ", InvestmentKind.Fund);

        investment.Name.Should().Be("Fondo indexado");
        var invalidName = () => Investment.Create(Guid.NewGuid(), " ", InvestmentKind.Fund);
        invalidName.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Valuation_should_reject_negative_value_and_empty_date()
    {
        var negative = () => InvestmentValuation.Create(Guid.NewGuid(), new DateOnly(2026, 12, 28), -1);
        var emptyDate = () => InvestmentValuation.Create(Guid.NewGuid(), default, 100);

        negative.Should().Throw<ArgumentOutOfRangeException>();
        emptyDate.Should().Throw<ArgumentException>();
    }
}
