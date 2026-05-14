namespace KRT.BANK.Application.Events
{
    public class AccountCreatedEvent : BaseEvent
    {
        public Guid Id { get; set; }
        public string HolderName { get; set; }
        public string CPF { get; set; }
    }
}
