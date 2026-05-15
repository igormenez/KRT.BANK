using KRT.BANK.Domain.Enums;

namespace KRT.BANK.Application.Events
{
    public class AccountUpdatedEvent : BaseEvent
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public AccountStatus Status { get; set; }
    }
}
