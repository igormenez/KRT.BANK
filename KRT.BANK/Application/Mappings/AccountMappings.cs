using KRT.BANK.Application.DTOs.Account;
using KRT.BANK.Domain.Entities;

namespace KRT.BANK.Application.Mappings;

internal static class AccountMappings
{
    public static AccountReturnDto ToReturnDto(this Account account) =>
        new(account.Id, account.Name, account.Cpf, account.Status);
}
