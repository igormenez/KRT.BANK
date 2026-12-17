namespace KRT.BANK.Application.Interfaces.Messaging;

public interface IRabbitMqPublisher
{
    Task PublishAsync<T>(T message, string routingKey, CancellationToken cancellationToken = default) where T : class;
}
