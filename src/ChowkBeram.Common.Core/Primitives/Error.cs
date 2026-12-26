namespace ChowkBeram.Common.Core.Primitives;

public sealed record CommonError
{
    public CommonError(string code, string message)
    {
        Code = string.IsNullOrWhiteSpace(code) ? throw new ArgumentException("An error code is required.", nameof(code)) : code;
        Message = string.IsNullOrWhiteSpace(message) ? throw new ArgumentException("An error message is required.", nameof(message)) : message;
    }

    public string Code { get; }
    public string Message { get; }

    internal static readonly CommonError Uninitialized = new("result.uninitialized", "Result was not initialized.");
    public static readonly CommonError None = new("none", "No error.");
}
