namespace KRT.BANK.Application.Events
{
    public class AccountUpdatedEvent : BaseEvent
    {
        public Guid Id { get; set; }

        public string HolderName { get; set; } = string.Empty;

        public bool Status { get; set; }
    }
}
