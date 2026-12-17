using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace KRT.BANK.Infrastructure.Messaging;

public interface IRabbitMqConnectionManager : IAsyncDisposable
{
    Task<IChannel> GetChannelAsync(CancellationToken cancellationToken = default);
}

public sealed class RabbitMqConnectionManager : IRabbitMqConnectionManager
{
    private readonly RabbitMqSettings _settings;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;
    private IChannel? _publishChannel;
    private bool _disposed;

    public RabbitMqConnectionManager(IOptions<RabbitMqSettings> options)
    {
        _settings = options.Value;
    }

    public Task<IChannel> GetChannelAsync(CancellationToken cancellationToken = default) =>
        EnsureConnectionAsync(cancellationToken);

    private async Task<IChannel> EnsureConnectionAsync(CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_publishChannel is { IsOpen: true })
        {
            return _publishChannel;
        }

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_publishChannel is { IsOpen: true })
            {
                return _publishChannel;
            }

            var factory = new ConnectionFactory
            {
                HostName = _settings.Host,
                Port = _settings.Port,
                UserName = _settings.User,
                Password = _settings.Password,
                AutomaticRecoveryEnabled = true
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            _publishChannel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);
            return _publishChannel;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_publishChannel is not null)
        {
            await _publishChannel.CloseAsync();
            await _publishChannel.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }

        _lock.Dispose();
        GC.SuppressFinalize(this);
    }
}
