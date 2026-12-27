namespace LocalFinance.XCutting;

public sealed class OperationResult
{
    private OperationResult(bool isSuccess, OperationError? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public OperationError? Error { get; }

    public static OperationResult Success() => new(true, null);

    public static OperationResult Failure(string code, string message) =>
        new(false, new OperationError(code, message));

    public static OperationResult Failure(OperationError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new OperationResult(false, error);
    }
}
