using KRT.BANK.Application.Interfaces.Messaging;
using KRT.BANK.Infrastructure.Messaging.Interface;

namespace KRT.BANK.Infrastructure.Messaging
{
    public class RabbitMqEventDispatcher : IEventDispatcher
    {
        private readonly IRabbitMqPublisher _publisher;

        public RabbitMqEventDispatcher(IRabbitMqPublisher publisher)
        {
            _publisher = publisher;
        }

        public async Task PublishAsync<T>(T message, string routingKey)
        {
            await _publisher.PublishAsync(message, routingKey);
        }
    }
}
