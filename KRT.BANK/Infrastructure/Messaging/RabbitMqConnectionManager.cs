using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace KRT.BANK.Infrastructure.Messaging
{
    public interface IRabbitMqConnectionManager : IAsyncDisposable
    {
        Task<IChannel> GetChannelAsync();
        Task<IChannel> GetPublishChannelAsync();
    }

    public class RabbitMqConnectionManager : IRabbitMqConnectionManager
    {
        private readonly RabbitMqSettings _settings;
        private IConnection? _connection;
        private IChannel? _publishChannel;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public RabbitMqConnectionManager(IOptions<RabbitMqSettings> options)
        {
            _settings = options.Value;
        }

        public async Task<IChannel> GetChannelAsync()
        {
            await EnsureConnectionAsync();
            return _publishChannel!;
        }

        public async Task<IChannel> GetPublishChannelAsync()
        {
            return await GetChannelAsync();
        }

        private async Task EnsureConnectionAsync()
        {
            if (_publishChannel != null && _publishChannel.IsOpen)
                return;

            await _lock.WaitAsync();
            try
            {
                if (_publishChannel != null && _publishChannel.IsOpen)
                    return;

                var factory = new ConnectionFactory
                {
                    HostName = _settings.Host,
                    Port = _settings.Port,
                    UserName = _settings.User,
                    Password = _settings.Password
                };

                _connection = await factory.CreateConnectionAsync();
                _publishChannel = await _connection.CreateChannelAsync();
            }
            finally
            {
                _lock.Release();
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_publishChannel != null)
                await _publishChannel.CloseAsync();
            if (_connection != null)
                await _connection.CloseAsync();
        }
    }
}
