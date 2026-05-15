using KRT.BANK.Application.Interfaces.Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace KRT.BANK.Infrastructure.Messaging
{
    public class RabbitMqInitializer : IHostedService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<RabbitMqInitializer> _logger;
        private readonly RabbitMqSettings _settings;

        public RabbitMqInitializer(
            IServiceProvider serviceProvider,
            IOptions<RabbitMqSettings> options,
            ILogger<RabbitMqInitializer> logger)
        {
            _serviceProvider = serviceProvider;
            _settings = options.Value;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await InitializeAsync();
        }

        public async Task InitializeAsync()
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var connectionManager = scope.ServiceProvider.GetRequiredService<IRabbitMqConnectionManager>();
                var channel = await connectionManager.GetChannelAsync();

                // Declarar Exchange
                await channel.ExchangeDeclareAsync(
                    exchange: _settings.ExchangeName,
                    type: ExchangeType.Direct,
                    durable: true);

                _logger.LogInformation("✅ Exchange declared: {ExchangeName}", _settings.ExchangeName);

                // Declarar Queue
                await channel.QueueDeclareAsync(
                    queue: _settings.QueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null);

                _logger.LogInformation("✅ Queue declared: {QueueName}", _settings.QueueName);

                // Criar bindings para TODAS as routing keys que você usa
                var routingKeys = new[]
                {
                    "account.created",
                    "account.updated",
                    "account.deleted",
                    _settings.RoutingKey // Routing key default do appsettings
                };

                foreach (var routingKey in routingKeys)
                {
                    await channel.QueueBindAsync(
                        queue: _settings.QueueName,
                        exchange: _settings.ExchangeName,
                        routingKey: routingKey);

                    _logger.LogInformation("✅ Binding created: {QueueName} -> {ExchangeName} with routing key '{RoutingKey}'",
                        _settings.QueueName, _settings.ExchangeName, routingKey);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error initializing RabbitMQ");
                throw;
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("RabbitMQ Initializer stopping");
            return Task.CompletedTask;
        }
    }
}