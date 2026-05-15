using KRT.BANK.Application.Interfaces.Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace KRT.BANK.Infrastructure.Messaging
{
    public class RabbitMqPublisher : IRabbitMqPublisher
    {
        private readonly IRabbitMqConnectionManager _connectionManager;
        private readonly RabbitMqSettings _settings;
        private readonly ILogger<RabbitMqPublisher> _logger;

        public RabbitMqPublisher(
            IRabbitMqConnectionManager connectionManager,
            IOptions<RabbitMqSettings> options,
            ILogger<RabbitMqPublisher> logger)
        {
            _connectionManager = connectionManager;
            _settings = options.Value;
            _logger = logger;
        }

        public async Task PublishAsync<T>(T message, string routingKey) where T : class
        {
            try
            {
                var channel = await _connectionManager.GetPublishChannelAsync();

                var json = JsonSerializer.Serialize(message, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                var body = Encoding.UTF8.GetBytes(json);

                var properties = new BasicProperties
                {
                    ContentType = "application/json",
                    DeliveryMode = DeliveryModes.Persistent
                };

                await channel.BasicPublishAsync(
                    exchange: _settings.ExchangeName,
                    routingKey: routingKey,
                    mandatory: true,
                    basicProperties: properties,
                    body: body);

                _logger.LogInformation("Message published: RoutingKey={RoutingKey}, EventType={EventType}",
                    routingKey, typeof(T).Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publishing message: {MessageType}", typeof(T).Name);
                throw;
            }
        }
    }
}
