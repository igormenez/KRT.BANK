using KRT.BANK.Application.DTOs.Account;
using KRT.BANK.Application.Events;
using KRT.BANK.Application.Interfaces.Cache;
using KRT.BANK.Application.Interfaces.Messaging;
using KRT.BANK.Application.Interfaces.Repositories;
using KRT.BANK.Domain.Entities;
using KRT.BANK.Domain.Enums;
using Moq;

namespace KRT.BANK.Tests.Mocks;

public static class MockRepository
{
    public static Mock<IAccountRepository> GetAccountRepository()
    {
        var accounts = new List<Account>
        {
            Account.Rehydrate(
                Guid.Parse("11111111-1111-1111-1111-111111111111"),
                "João Silva",
                "123.456.789-00",
                AccountStatus.Active),
            Account.Rehydrate(
                Guid.Parse("22222222-2222-2222-2222-222222222222"),
                "Maria Santos",
                "987.654.321-00",
                AccountStatus.Inactive)
        };

        var mockRepo = new Mock<IAccountRepository>();

        mockRepo.Setup(repo => repo.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => accounts.FirstOrDefault(a => a.Id == id));

        mockRepo.Setup(repo => repo.GetByCpfAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string cpf, CancellationToken _) => accounts.FirstOrDefault(a => a.Cpf == cpf));

        mockRepo.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(accounts);

        mockRepo.Setup(repo => repo.CreateAsync(It.IsAny<Account>(), It.IsAny<CancellationToken>()))
            .Callback((Account account, CancellationToken _) => accounts.Add(account))
            .Returns(Task.CompletedTask);

        mockRepo.Setup(repo => repo.UpdateAsync(It.IsAny<Account>(), It.IsAny<CancellationToken>()))
            .Callback((Account account, CancellationToken _) =>
            {
                var index = accounts.FindIndex(a => a.Id == account.Id);
                if (index != -1)
                {
                    accounts[index] = account;
                }
            })
            .Returns(Task.CompletedTask);

        mockRepo.Setup(repo => repo.DeleteAsync(It.IsAny<Account>(), It.IsAny<CancellationToken>()))
            .Callback((Account account, CancellationToken _) => accounts.Remove(account))
            .Returns(Task.CompletedTask);

        return mockRepo;
    }

    public static Mock<ICacheService> GetCacheService()
    {
        var mockCache = new Mock<ICacheService>();
        var cacheStore = new Dictionary<string, object>();

        mockCache.Setup(cache => cache.GetAsync<AccountReturnDto>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, CancellationToken _) =>
                cacheStore.TryGetValue(key, out var value) ? (AccountReturnDto)value : null);

        mockCache.Setup(cache => cache.GetAsync<List<AccountReturnDto>>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string key, CancellationToken _) =>
                cacheStore.TryGetValue(key, out var value) ? (List<AccountReturnDto>)value : null);

        mockCache.Setup(cache => cache.SetAsync(It.IsAny<string>(), It.IsAny<AccountReturnDto>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .Callback((string key, AccountReturnDto value, TimeSpan? _, CancellationToken _) => cacheStore[key] = value)
            .Returns(Task.CompletedTask);

        mockCache.Setup(cache => cache.SetAsync(It.IsAny<string>(), It.IsAny<List<AccountReturnDto>>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
            .Callback((string key, List<AccountReturnDto> value, TimeSpan? _, CancellationToken _) => cacheStore[key] = value)
            .Returns(Task.CompletedTask);

        mockCache.Setup(cache => cache.RemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string key, CancellationToken _) => cacheStore.Remove(key))
            .Returns(Task.CompletedTask);

        return mockCache;
    }

    public static Mock<IRabbitMqPublisher> GetPublisher()
    {
        var mockPublisher = new Mock<IRabbitMqPublisher>();
        mockPublisher
            .Setup(pub => pub.PublishAsync(It.IsAny<AccountCreatedEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        mockPublisher
            .Setup(pub => pub.PublishAsync(It.IsAny<AccountUpdatedEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        mockPublisher
            .Setup(pub => pub.PublishAsync(It.IsAny<AccountDeletedEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return mockPublisher;
    }
}
