using KRT.BANK.Application.DTOs.Account;
using KRT.BANK.Domain.Entities;

namespace KRT.BANK.Application.Interfaces.Services
{
    public interface IAccountService
    {
        Task<List<Account>> GetAllAsync();

        Task<Account?> GetByIdAsync(Guid id);

        Task<Account?> GetByCpfAsync(string cpf);

        Task<Account> CreateAsync(CreateAccountDto dto);

        Task<bool> UpdateAsync(Guid id, UpdateAccountDto dto);

        Task<bool> DeleteAsync(Guid id);
    }
}
