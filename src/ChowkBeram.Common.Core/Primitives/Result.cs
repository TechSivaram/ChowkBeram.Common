namespace ChowkBeram.Common.Core.Primitives;

public readonly record struct Result<T>(T? Value, CommonError Error)
{
    public bool IsSuccess => Error == CommonError.None;
}

public static class Result
{
    public static Result<T> Success<T>(T value) => new(value, CommonError.None);
    public static Result<T> Failure<T>(CommonError error) => new(default, error);
}
