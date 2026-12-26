namespace ChowkBeram.Common.Messaging;

public interface IIntegrationMessage
{
    Guid MessageId { get; }
    DateTimeOffset OccurredAt { get; }
}

public interface IMessagePublisher
{
    Task PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : IIntegrationMessage;
}
