using KRT.BANK.Domain.Enums;

namespace KRT.BANK.Domain.Entities
{
    public class Account
    {
        public Guid Id { get; set; }

        public string HolderName { get; set; }

        public string CPF { get; set; }

        public AccountStatus Status { get; set; }
    }
}
