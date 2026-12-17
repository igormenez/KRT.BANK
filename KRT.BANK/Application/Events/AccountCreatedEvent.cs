namespace KRT.BANK.Application.Events;

public sealed class AccountCreatedEvent : BaseEvent
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Cpf { get; init; } = string.Empty;
}
