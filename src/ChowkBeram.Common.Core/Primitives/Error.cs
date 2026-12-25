namespace ChowkBeram.Common.Core.Primitives;

public sealed record CommonError(string Code, string Message)
{
    public static readonly CommonError None = new(string.Empty, string.Empty);
}
