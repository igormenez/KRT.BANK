namespace KRT.BANK.Application.Events
{
    public class AccountDeletedEvent : BaseEvent
    {
        public Guid Id { get; set; }
    }
}
