using KRT.BANK.Domain.Enums;

namespace KRT.BANK.Application.DTOs.Account
{
    public class AccountReturnDto
    {
        public AccountReturnDto(Guid Id, string Name, string CPF, AccountStatus Status)
        {
            this.Id = Id;
            this.CPF = CPF;
            this.Name = Name;
            this.Status = Status.ToString();
        }

        public Guid Id { get; set; }

        public string Name { get; set; }

        public string CPF { get; set; }
        public string Status { get; set; }

    }
}
