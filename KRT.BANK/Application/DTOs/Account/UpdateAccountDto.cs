using KRT.BANK.Domain.Enums;

namespace KRT.BANK.Application.DTOs.Account
{
    public class UpdateAccountDto
    {
        public string HolderName { get; set; }

        public AccountStatus Status { get; set; }
    }
}
