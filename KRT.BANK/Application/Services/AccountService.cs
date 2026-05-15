namespace KRT.BANK.Application.Services
{
    using KRT.BANK.Application.Common.Exceptions;
    using KRT.BANK.Application.DTOs.Account;
    using KRT.BANK.Application.Events;
    using KRT.BANK.Application.Interfaces.Cache;
    using KRT.BANK.Application.Interfaces.Messaging;
    using KRT.BANK.Application.Interfaces.Repositories;
    using KRT.BANK.Application.Interfaces.Services;
    using KRT.BANK.Domain.Common;
    using KRT.BANK.Domain.Entities;
    using KRT.BANK.Domain.Enums;
    using KRT.BANK.Infrastructure.Messaging;

    public class AccountService : IAccountService
    {
        private readonly IAccountRepository _repository;

        private readonly IRabbitMqPublisher _publisher;

        private readonly ILogger<AccountService> _logger;

        private readonly ICacheService _cache;

        public AccountService(
            IAccountRepository repository,
            IRabbitMqPublisher publisher,
            ILogger<AccountService> logger,
            ICacheService cache)
        {
            _repository = repository;
            _publisher = publisher;
            _logger = logger;
            _cache = cache;
        }

        public async Task<AccountReturnDto> GetByIdAsync(Guid id)
        {
            try
            {
                var cacheKey = $"account:{id}";

                var cachedAccount = await _cache.GetAsync<AccountReturnDto>(cacheKey);
                if (cachedAccount != null)
                {
                    _logger.LogInformation("Account {AccountId} retrieved from CACHE", id);
                    return cachedAccount;
                }

                _logger.LogInformation("Account {AccountId} not in cache, querying database", id);

                var account = await _repository.GetByIdAsync(id);
                if (account == null)
                    throw new NotFoundException($"Account with ID {id} not found");

                await _cache.SetAsync(cacheKey, account, TimeSpan.FromHours(1));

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

                await _cache.RemoveAsync("accounts:all");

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

                await _cache.SetAsync($"account:{account.Id}", account, TimeSpan.FromHours(1));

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

                await _cache.RemoveAsync($"account:{id}");
                await _cache.RemoveAsync("accounts:all");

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

                await _cache.RemoveAsync($"account:{id}");
                await _cache.RemoveAsync("accounts:all");

                await _publisher.PublishAsync(new AccountDeletedEvent
                {
                    Id = id
                }, "account.deleted");
            }
            catch (NotFoundException)  
            {
                throw;  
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
                var cacheKey = $"account:{cpf}";

                var cachedAccount = await _cache.GetAsync<AccountReturnDto>(cacheKey);
                if (cachedAccount != null)
                {
                    _logger.LogInformation("Account {cpf} retrieved from CACHE", cpf);
                    return cachedAccount;
                }

                _logger.LogInformation("Account {cpf} not in cache, querying database", cpf);

                var account = await _repository.GetByCpfAsync(cpf);
                if (account == null)
                    throw new NotFoundException($"Account with CPF {cpf} not found");

                await _cache.SetAsync(cacheKey, account, TimeSpan.FromHours(1));

                return new AccountReturnDto(account.Id, account.Name, account.CPF, account.Status);
            }
            catch (NotFoundException)  
            {
                throw;  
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
                const string cacheKey = "accounts:all";

                var cachedAccounts = await _cache.GetAsync<List<AccountReturnDto>>(cacheKey);
                if (cachedAccounts != null)
                {
                    _logger.LogInformation("All accounts retrieved from CACHE");
                    return cachedAccounts;
                }

                _logger.LogInformation("All accounts not in cache, querying database");

                var accounts = await _repository.GetAllAsync();

                var accountDtos = accounts.Select(a => new AccountReturnDto(a.Id, a.Name, a.CPF, a.Status)).ToList();

                await _cache.SetAsync(cacheKey, accountDtos, TimeSpan.FromMinutes(15));

                return accountDtos;
            }
            catch (AppException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all accounts");
                throw new AppException("An error occurred while retrieving accounts", 500);
            }
        }

    }
}