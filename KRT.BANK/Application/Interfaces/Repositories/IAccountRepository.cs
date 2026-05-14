using KRT.BANK.Domain.Entities;

namespace KRT.BANK.Application.Interfaces.Repositories
{
    public interface IAccountRepository
    {
        Task<List<Account>> GetAllAsync();

        Task<Account?> GetByIdAsync(Guid id);

        Task<Account?> GetByCpfAsync(string cpf);

        Task CreateAsync(Account account);

        Task UpdateAsync(Account account);

        Task DeleteAsync(Account account);
    }
}
