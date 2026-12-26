namespace ChowkBeram.Common.Core.Primitives;

public readonly struct Result<T>
{
    private Result(T? value, CommonError error, bool isSuccess)
    {
        Value = value;
        Error = error;
        IsSuccess = isSuccess;
    }

    public T? Value { get; }
    public CommonError Error { get; }
    public bool IsSuccess { get; }

    internal static Result<T> CreateSuccess(T value) => new(value, CommonError.None, true);
    internal static Result<T> CreateFailure(CommonError error) => new(default, error, false);
}

public static class Result
{
    public static Result<T> Success<T>(T value) => Result<T>.CreateSuccess(value);

    public static Result<T> Failure<T>(CommonError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        if (error == CommonError.None) throw new ArgumentException("A failure must contain a real error.", nameof(error));
        return Result<T>.CreateFailure(error);
    }
}
