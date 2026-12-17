using KRT.BANK.Domain.Enums;

namespace KRT.BANK.Application.Events;

public sealed class AccountUpdatedEvent : BaseEvent
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public AccountStatus Status { get; init; }
}
