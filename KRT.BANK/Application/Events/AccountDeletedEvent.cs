namespace KRT.BANK.Application.Events;

public sealed class AccountDeletedEvent : BaseEvent
{
    public Guid Id { get; init; }
}
