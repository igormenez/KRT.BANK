using KRT.BANK.Application.DTOs.Account;
using KRT.BANK.Application.Interfaces.Cache;
using KRT.BANK.Application.Interfaces.Messaging;
using KRT.BANK.Application.Interfaces.Repositories;
using KRT.BANK.Domain.Entities;
using KRT.BANK.Domain.Enums;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;

namespace KRT.BANK.Tests.Mocks
{
    public static class MockRepository
    {
        public static Mock<IAccountRepository> GetAccountRepository()
        {
            var accounts = new List<Account>
            {
                new Account
                {
                    Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    Name = "João Silva",
                    CPF = "123.456.789-00",
                    Status = AccountStatus.Active
                },
                new Account
                {
                    Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    Name = "Maria Santos",
                    CPF = "987.654.321-00",
                    Status = AccountStatus.Inactive
                }
            };

            var mockRepo = new Mock<IAccountRepository>();

            mockRepo.Setup(repo => repo.GetByIdAsync(It.IsAny<Guid>()))
                .ReturnsAsync((Guid id) => accounts.FirstOrDefault(a => a.Id == id));

            mockRepo.Setup(repo => repo.GetByCpfAsync(It.IsAny<string>()))
                .ReturnsAsync((string cpf) => accounts.FirstOrDefault(a => a.CPF == cpf));

            mockRepo.Setup(repo => repo.GetAllAsync())
                .ReturnsAsync(accounts);

            mockRepo.Setup(repo => repo.CreateAsync(It.IsAny<Account>()))
                .Callback((Account account) => accounts.Add(account))
                .Returns(Task.CompletedTask);

            mockRepo.Setup(repo => repo.UpdateAsync(It.IsAny<Account>()))
                .Callback((Account account) =>
                {
                    var index = accounts.FindIndex(a => a.Id == account.Id);
                    if (index != -1)
                        accounts[index] = account;
                })
                .Returns(Task.CompletedTask);

            mockRepo.Setup(repo => repo.DeleteAsync(It.IsAny<Account>()))
                .Callback((Account account) => accounts.Remove(account))
                .Returns(Task.CompletedTask);

            return mockRepo;
        }

        public static Mock<ICacheService> GetCacheService()
        {
            var mockCache = new Mock<ICacheService>();
            var cacheStore = new Dictionary<string, object>();

            // Setup para GetAsync<AccountReturnDto>
            mockCache.Setup(cache => cache.GetAsync<AccountReturnDto>(It.IsAny<string>()))
                .ReturnsAsync((string key) =>
                {
                    if (cacheStore.ContainsKey(key))
                        return (AccountReturnDto)cacheStore[key];
                    return null;
                });

            // Setup para GetAsync<List<AccountReturnDto>>
            mockCache.Setup(cache => cache.GetAsync<List<AccountReturnDto>>(It.IsAny<string>()))
                .ReturnsAsync((string key) =>
                {
                    if (cacheStore.ContainsKey(key))
                        return (List<AccountReturnDto>)cacheStore[key];
                    return null;
                });

            // Setup para GetAsync<Account> (para o cache de conta individual)
            mockCache.Setup(cache => cache.GetAsync<Account>(It.IsAny<string>()))
                .ReturnsAsync((string key) =>
                {
                    if (cacheStore.ContainsKey(key))
                        return (Account)cacheStore[key];
                    return null;
                });

            // Setup para SetAsync<Account> (quando salva Account no cache)
            mockCache.Setup(cache => cache.SetAsync(It.IsAny<string>(), It.IsAny<Account>(), It.IsAny<TimeSpan?>()))
                .Callback((string key, object value, TimeSpan? expiration) =>
                {
                    cacheStore[key] = value;
                })
                .Returns(Task.CompletedTask);

            // Setup para SetAsync<AccountReturnDto>
            mockCache.Setup(cache => cache.SetAsync(It.IsAny<string>(), It.IsAny<AccountReturnDto>(), It.IsAny<TimeSpan?>()))
                .Callback((string key, object value, TimeSpan? expiration) =>
                {
                    cacheStore[key] = value;
                })
                .Returns(Task.CompletedTask);

            // Setup para SetAsync<List<AccountReturnDto>>
            mockCache.Setup(cache => cache.SetAsync(It.IsAny<string>(), It.IsAny<List<AccountReturnDto>>(), It.IsAny<TimeSpan?>()))
                .Callback((string key, object value, TimeSpan? expiration) =>
                {
                    cacheStore[key] = value;
                })
                .Returns(Task.CompletedTask);

            mockCache.Setup(cache => cache.RemoveAsync(It.IsAny<string>()))
                .Callback((string key) => cacheStore.Remove(key))
                .Returns(Task.CompletedTask);

            mockCache.Setup(cache => cache.ExistsAsync(It.IsAny<string>()))
                .ReturnsAsync((string key) => cacheStore.ContainsKey(key));

            return mockCache;
        }

        public static Mock<IRabbitMqPublisher> GetPublisher()
        {
            var mockPublisher = new Mock<IRabbitMqPublisher>();

            mockPublisher.Setup(pub => pub.PublishAsync(It.IsAny<object>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            return mockPublisher;
        }
    }
}
