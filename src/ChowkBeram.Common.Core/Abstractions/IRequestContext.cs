namespace ChowkBeram.Common.Core.Abstractions;

public interface IRequestContext
{
    string? CorrelationId { get; }
    string? UserId { get; }
}
