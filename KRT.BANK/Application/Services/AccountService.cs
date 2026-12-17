using KRT.BANK.Application.Common;
using KRT.BANK.Application.Common.Exceptions;
using KRT.BANK.Application.Common.Messaging;
using KRT.BANK.Application.DTOs.Account;
using KRT.BANK.Application.Events;
using KRT.BANK.Application.Interfaces.Cache;
using KRT.BANK.Application.Interfaces.Messaging;
using KRT.BANK.Application.Interfaces.Repositories;
using KRT.BANK.Application.Interfaces.Services;
using KRT.BANK.Application.Mappings;
using KRT.BANK.Domain.Entities;

namespace KRT.BANK.Application.Services;

public sealed class AccountService : IAccountService
{
    private static readonly TimeSpan AccountCacheDuration = TimeSpan.FromHours(1);
    private static readonly TimeSpan AccountListCacheDuration = TimeSpan.FromMinutes(15);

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

    public async Task<AccountReturnDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.AccountById(id);
        var cachedAccount = await _cache.GetAsync<AccountReturnDto>(cacheKey, cancellationToken);
        if (cachedAccount is not null)
        {
            _logger.LogDebug("Account {AccountId} retrieved from cache", id);
            return cachedAccount;
        }

        var account = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Account with ID {id} not found");

        var dto = account.ToReturnDto();
        await _cache.SetAsync(cacheKey, dto, AccountCacheDuration, cancellationToken);
        return dto;
    }

    public async Task<AccountReturnDto> CreateAsync(CreateAccountDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new AppException("Holder name is required");
        }

        var existing = await _repository.GetByCpfAsync(dto.Cpf, cancellationToken);
        if (existing is not null)
        {
            throw new ConflictException($"CPF {dto.Cpf} already exists");
        }

        var account = Account.Create(dto.Name, dto.Cpf);
        await _repository.CreateAsync(account, cancellationToken);
        await InvalidateListCacheAsync(cancellationToken);

        await PublishSafelyAsync(
            new AccountCreatedEvent
            {
                Id = account.Id,
                Name = account.Name,
                Cpf = account.Cpf
            },
            RoutingKeys.AccountCreated,
            cancellationToken);

        var result = account.ToReturnDto();
        await _cache.SetAsync(CacheKeys.AccountById(account.Id), result, AccountCacheDuration, cancellationToken);
        return result;
    }

    public async Task<AccountReturnDto> UpdateAsync(Guid id, UpdateAccountDto dto, CancellationToken cancellationToken = default)
    {
        var account = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Account with ID {id} not found");

        account.Update(dto.Name, dto.Status);
        await _repository.UpdateAsync(account, cancellationToken);
        await InvalidateAccountCacheAsync(id, cancellationToken);

        await PublishSafelyAsync(
            new AccountUpdatedEvent
            {
                Id = account.Id,
                Name = account.Name,
                Status = account.Status
            },
            RoutingKeys.AccountUpdated,
            cancellationToken);

        return account.ToReturnDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var account = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Account with ID {id} not found");

        await _repository.DeleteAsync(account, cancellationToken);
        await InvalidateAccountCacheAsync(id, cancellationToken);

        await PublishSafelyAsync(
            new AccountDeletedEvent { Id = id },
            RoutingKeys.AccountDeleted,
            cancellationToken);
    }

    public async Task<AccountReturnDto> GetByCpfAsync(string cpf, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.AccountByCpf(cpf);
        var cachedAccount = await _cache.GetAsync<AccountReturnDto>(cacheKey, cancellationToken);
        if (cachedAccount is not null)
        {
            _logger.LogDebug("Account with CPF {Cpf} retrieved from cache", cpf);
            return cachedAccount;
        }

        var account = await _repository.GetByCpfAsync(cpf, cancellationToken)
            ?? throw new NotFoundException($"Account with CPF {cpf} not found");

        var dto = account.ToReturnDto();
        await _cache.SetAsync(cacheKey, dto, AccountCacheDuration, cancellationToken);
        return dto;
    }

    public async Task<IReadOnlyList<AccountReturnDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var cachedAccounts = await _cache.GetAsync<List<AccountReturnDto>>(CacheKeys.AllAccounts, cancellationToken);
        if (cachedAccounts is not null)
        {
            _logger.LogDebug("All accounts retrieved from cache");
            return cachedAccounts;
        }

        var accounts = await _repository.GetAllAsync(cancellationToken);
        var accountDtos = accounts.Select(account => account.ToReturnDto()).ToList();
        await _cache.SetAsync(CacheKeys.AllAccounts, accountDtos, AccountListCacheDuration, cancellationToken);
        return accountDtos;
    }

    private async Task PublishSafelyAsync<T>(T message, string routingKey, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            await _publisher.PublishAsync(message, routingKey, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish {EventType} with routing key {RoutingKey}", typeof(T).Name, routingKey);
        }
    }

    private async Task InvalidateAccountCacheAsync(Guid id, CancellationToken cancellationToken)
    {
        await _cache.RemoveAsync(CacheKeys.AccountById(id), cancellationToken);
        await InvalidateListCacheAsync(cancellationToken);
    }

    private Task InvalidateListCacheAsync(CancellationToken cancellationToken) =>
        _cache.RemoveAsync(CacheKeys.AllAccounts, cancellationToken);
}
