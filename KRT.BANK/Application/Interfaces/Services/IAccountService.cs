using KRT.BANK.Application.DTOs.Account;
using KRT.BANK.Domain.Entities;

namespace KRT.BANK.Application.Interfaces.Services
{
    public interface IAccountService
    {
        Task<List<AccountReturnDto>> GetAllAsync();

        Task<AccountReturnDto?> GetByIdAsync(Guid id);

        Task<AccountReturnDto?> GetByCpfAsync(string cpf);

        Task<AccountReturnDto> CreateAsync(CreateAccountDto dto);

        Task<AccountReturnDto> UpdateAsync(Guid id, UpdateAccountDto dto);

        Task DeleteAsync(Guid id);
    }
}
