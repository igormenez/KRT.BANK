namespace KRT.BANK.Infrastructure.Messaging.Interface
{
    public interface IRabbitMqPublisher
    {
        Task PublishAsync<T>(T message, string routingKey);
    }
}
