using KRT.BANK.Application.Common.Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace KRT.BANK.Infrastructure.Messaging;

public sealed class RabbitMqInitializer : BackgroundService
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

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await InitializeAsync(stoppingToken);
                return;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "RabbitMQ is not ready yet. Retrying in 5 seconds");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task InitializeAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var connectionManager = scope.ServiceProvider.GetRequiredService<IRabbitMqConnectionManager>();
        var channel = await connectionManager.GetChannelAsync(cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: _settings.ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: _settings.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var routingKeys = RoutingKeys.All
            .Append(_settings.RoutingKey)
            .Where(key => !string.IsNullOrWhiteSpace(key))
            .Distinct(StringComparer.Ordinal);

        foreach (var routingKey in routingKeys)
        {
            await channel.QueueBindAsync(
                queue: _settings.QueueName,
                exchange: _settings.ExchangeName,
                routingKey: routingKey,
                cancellationToken: cancellationToken);
        }

        _logger.LogInformation(
            "RabbitMQ initialized. Exchange={ExchangeName}, Queue={QueueName}",
            _settings.ExchangeName,
            _settings.QueueName);
    }
}
