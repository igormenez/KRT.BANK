namespace KRT.BANK.Application.Services
{
    using KRT.BANK.Application.Common.Exceptions;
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

        private readonly IRabbitMqPublisher _publisher;

        private readonly ILogger<AccountService> _logger;


        public AccountService(
            IAccountRepository repository,
            IRabbitMqPublisher publisher,
            ILogger<AccountService> logger)
        {
            _repository = repository;
            _publisher = publisher;
            _logger = logger;
        }

        public async Task<AccountReturnDto> GetByIdAsync(Guid id)
        {
            try
            {
                var account = await _repository.GetByIdAsync(id);
                if (account == null)
                    throw new NotFoundException($"Account with ID {id} not found");

                return new AccountReturnDto(account.Id, account.Name, account.CPF, account.Status);
            }
            catch (AppException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting account {AccountId}", id);
                throw new AppException("An error occurred while retrieving the account", 500);
            }

        }

        public async Task<AccountReturnDto> CreateAsync(CreateAccountDto dto)
        {
            try
            {
                var existing = await _repository.GetByCpfAsync(dto.CPF);
                if (existing != null)
                    throw new ConflictException($"CPF {dto.CPF} already exists");

                if (string.IsNullOrWhiteSpace(dto.Name))
                    throw new AppException("Holder name is required");

                var account = new Account
                {
                    Id = Guid.NewGuid(),
                    Name = dto.Name,
                    CPF = dto.CPF,
                    Status = AccountStatus.Active
                };

                await _repository.CreateAsync(account);

                try
                {
                    await _publisher.PublishAsync(new AccountCreatedEvent
                    {
                        Id = account.Id,
                        Name = account.Name,
                        CPF = account.CPF
                    }, "account.created");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to publish event for account {AccountId}", account.Id);
                }

                return new AccountReturnDto(account.Id, account.Name, account.CPF, account.Status);
            }
            catch (AppException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating account with CPF {CPF}", dto.CPF);
                throw new AppException("An error occurred while creating the account", 500);
            }
        }

        public async Task<AccountReturnDto> UpdateAsync(Guid id, UpdateAccountDto dto)
        {
            try
            {
                var account = await _repository.GetByIdAsync(id);
                if (account == null)
                    throw new NotFoundException($"Account with ID {id} not found");

                account.Name = dto.Name;
                account.Status = dto.Status;

                await _repository.UpdateAsync(account);

                await _publisher.PublishAsync(new AccountUpdatedEvent
                {
                    Id = account.Id,
                    Name = account.Name,
                    Status = account.Status
                }, "account.updated");

                return new AccountReturnDto(account.Id, account.Name, account.CPF, account.Status);
            }
            catch (AppException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating account {AccountId}", id);
                throw new AppException("An error occurred while updating the account", 500);
            }
        }

        public async Task DeleteAsync(Guid id)
        {
            try
            {
                var account = await _repository.GetByIdAsync(id);
                if (account == null)
                    throw new NotFoundException($"Account with ID {id} not found");

                await _repository.DeleteAsync(account);

                await _publisher.PublishAsync(new AccountDeletedEvent
                {
                    Id = id
                }, "account.deleted");
            }
            catch (AppException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting account {AccountId}", id);
                throw new AppException("An error occurred while deleting the account", 500);
            }
        }

        public async Task<AccountReturnDto?> GetByCpfAsync(string cpf)
        {

            try
            {
                var account = await _repository.GetByCpfAsync(cpf);
                if (account == null)
                    throw new NotFoundException($"Account with CPF {cpf} not found");

                return new AccountReturnDto(account.Id, account.Name, account.CPF, account.Status);
            }
            catch (AppException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting account {CPF}", cpf);
                throw new AppException("An error occurred while retrieving the account", 500);
            }
        }

        public async Task<List<AccountReturnDto>> GetAllAsync()
        {
            try
            {
                var accounts = await _repository.GetAllAsync();
                return accounts.Select(a => new AccountReturnDto(a.Id, a.Name, a.CPF, a.Status)).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all accounts");
                throw new AppException("An error occurred while retrieving accounts", 500);
            }
        }
        
    }
}