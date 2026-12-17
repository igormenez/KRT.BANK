namespace KRT.BANK.Infrastructure.Messaging;

public sealed class RabbitMqSettings
{
    public const string SectionName = "RabbitMq";

    public string Host { get; init; } = string.Empty;

    public string User { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public int Port { get; init; } = 5672;

    public string ExchangeName { get; init; } = string.Empty;

    public string QueueName { get; init; } = string.Empty;

    public string RoutingKey { get; init; } = string.Empty;

    public bool IsValid =>
        !string.IsNullOrWhiteSpace(Host)
        && !string.IsNullOrWhiteSpace(User)
        && !string.IsNullOrWhiteSpace(ExchangeName)
        && !string.IsNullOrWhiteSpace(QueueName)
        && Port > 0;
}
