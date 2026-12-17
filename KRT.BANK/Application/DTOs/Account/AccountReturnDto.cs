using KRT.BANK.Domain.Enums;

namespace KRT.BANK.Application.DTOs.Account;

public sealed record AccountReturnDto(Guid Id, string Name, string Cpf, string Status)
{
    public AccountReturnDto(Guid id, string name, string cpf, AccountStatus status)
        : this(id, name, cpf, status.ToString())
    {
    }
}
