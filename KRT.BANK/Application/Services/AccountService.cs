namespace KRT.BANK.Application.Services
{
    using KRT.BANK.Application.DTOs.Account;
    using KRT.BANK.Application.Events;
    using KRT.BANK.Application.Interfaces.Messaging;
    using KRT.BANK.Application.Interfaces.Repositories;
    using KRT.BANK.Application.Interfaces.Services;
    using KRT.BANK.Domain.Entities;
    using KRT.BANK.Domain.Enums;
    using KRT.BANK.Infrastructure.Messaging;

    public class AccountService : IAccountService
    {
        private readonly IAccountRepository _repository;

        private readonly IEventDispatcher _publisher;

        public AccountService(
            IAccountRepository repository,
            IEventDispatcher publisher)
        {
            _repository = repository;
            _publisher = publisher;
        }

        public async Task<List<Account>> GetAllAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<Account?> GetByIdAsync(Guid id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Account> CreateAsync(CreateAccountDto dto)
        {
            var existing = await _repository.GetByCpfAsync(dto.CPF);

            if (existing != null)
                throw new Exception("CPF already exists");

            var account = new Account
            {
                Id = Guid.NewGuid(),
                HolderName = dto.HolderName,
                CPF = dto.CPF,
                Status = AccountStatus.Active
            };

            await _repository.CreateAsync(account);

            await _publisher.PublishAsync(new AccountCreatedEvent
            {
                Id = account.Id,
                HolderName = account.HolderName,
                CPF = account.CPF
            },
            RoutingKeys.AccountCreated);

            return account;
        }

        public async Task<bool> UpdateAsync(
            Guid id,
            UpdateAccountDto dto)
        {
            var account =
                await _repository.GetByIdAsync(id);

            if (account == null)
            {
                return false;
            }

            account.HolderName = dto.HolderName;
            account.Status = dto.Status;

            await _repository.UpdateAsync(account);

            await _publisher.PublishAsync(
                new AccountUpdatedEvent
                {
                    Id = account.Id,
                    HolderName = account.HolderName,
                    Status = account.Status == AccountStatus.Active
                },
                RoutingKeys.AccountUpdated);

            return true;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var account =
                await _repository.GetByIdAsync(id);

            if (account == null)
            {
                return false;
            }

            await _repository.DeleteAsync(account);

            await _publisher.PublishAsync(
                new AccountDeletedEvent
                {
                    Id = id
                },
                RoutingKeys.AccountDeleted);

            return true;
        }

        public async Task<Account?> GetByCpfAsync(string cpf)
        {
            return await _repository.GetByCpfAsync(cpf);
        }
    }
}