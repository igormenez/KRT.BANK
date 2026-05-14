using KRT.BANK.Domain.Enums;

namespace KRT.BANK.Application.DTOs.Account
{
    public class AccountResponseDto
    {
        public Guid Id { get; set; }
        public string HolderName { get; set; }
        public string CPF { get; set; }
        public AccountStatus Status { get; set; }
    }
}
