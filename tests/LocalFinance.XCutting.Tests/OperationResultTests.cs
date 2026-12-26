using FluentAssertions;

using LocalFinance.XCutting;

using Xunit;

namespace LocalFinance.XCutting.Tests;

public sealed class OperationResultTests
{
    [Fact]
    public void Success_should_have_no_error()
    {
        var result = OperationResult.Success();

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Failure_should_keep_code_and_message()
    {
        var result = OperationResult.Failure("invalid_amount", "El importe no es valido.");

        result.IsSuccess.Should().BeFalse();
        result.IsFailure.Should().BeTrue();
        result.Error.Should().NotBeNull();
        result.Error!.Code.Should().Be("invalid_amount");
        result.Error.Message.Should().Be("El importe no es valido.");
    }

    [Fact]
    public void Failure_with_error_should_reject_null()
    {
        Action act = () => OperationResult.Failure((OperationError)null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Generic_success_should_keep_value()
    {
        var result = OperationResult<int>.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Generic_failure_should_have_no_value()
    {
        var result = OperationResult<int>.Failure("not_found", "No existe.");

        result.IsSuccess.Should().BeFalse();
        result.Value.Should().Be(0);
        result.Error!.Code.Should().Be("not_found");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Error_should_reject_empty_code(string code)
    {
        Action act = () => new OperationError(code, "mensaje");

        act.Should().Throw<ArgumentException>();
    }
}
