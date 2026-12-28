using FluentAssertions;

using LocalFinance.XCutting;

using Xunit;

namespace LocalFinance.XCutting.Tests;

public sealed class MoneyParserTests
{
    [Theory]
    [InlineData("-12,34", -1234)]
    [InlineData("(12,34)", -1234)]
    [InlineData("12,34-", -1234)]
    [InlineData("12,34 EUR", 1234)]
    [InlineData("12,34 \u20AC", 1234)]
    [InlineData("1.234,56", 123456)]
    [InlineData("1,234.56", 123456)]
    [InlineData("1.234", 123400)]
    [InlineData("12.5", 1250)]
    [InlineData("+2.000,00", 200000)]
    public void Should_parse_common_amount_formats(string text, long expectedCents)
    {
        var parsed = MoneyParser.TryParseCents(text, out var cents);

        parsed.Should().BeTrue();
        cents.Should().Be(expectedCents);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("12,34,56")]
    [InlineData("02/12/2026")]
    public void Should_reject_non_amount_text(string text)
    {
        MoneyParser.TryParseCents(text, out _).Should().BeFalse();
    }
}
