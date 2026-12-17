using KRT.BANK.Application.DTOs.Account;

namespace KRT.BANK.Application.Interfaces.Services;

public interface IAccountService
{
    Task<IReadOnlyList<AccountReturnDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<AccountReturnDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<AccountReturnDto> GetByCpfAsync(string cpf, CancellationToken cancellationToken = default);

    Task<AccountReturnDto> CreateAsync(CreateAccountDto dto, CancellationToken cancellationToken = default);

    Task<AccountReturnDto> UpdateAsync(Guid id, UpdateAccountDto dto, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
