using KRT.BANK.Domain.Enums;

namespace KRT.BANK.Application.DTOs.Account
{
    public class UpdateAccountDto
    {
        public string Name { get; set; }

        public AccountStatus Status { get; set; }
    }
}
