namespace KRT.BANK.Application.Interfaces.Messaging
{
    public interface IEventDispatcher
    {
        Task PublishAsync<T>(T @event, string routingKey);
    }
}
