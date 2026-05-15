using FluentAssertions;
using KRT.BANK.Application.Common.Exceptions;
using KRT.BANK.Application.DTOs.Account;
using KRT.BANK.Application.Events;
using KRT.BANK.Application.Interfaces.Cache;
using KRT.BANK.Application.Interfaces.Messaging;
using KRT.BANK.Application.Interfaces.Repositories;
using KRT.BANK.Application.Services;
using KRT.BANK.Domain.Entities;
using KRT.BANK.Domain.Enums;
using KRT.BANK.Tests.Mocks;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KRT.BANK.Tests.UnitTests.Application
{
    public class AccountServiceTests
    {
        private readonly Mock<IAccountRepository> _mockRepo;
        private readonly Mock<ICacheService> _mockCache;
        private readonly Mock<IRabbitMqPublisher> _mockPublisher;
        private readonly AccountService _accountService;

        public AccountServiceTests()
        {
            _mockRepo = KRT.BANK.Tests.Mocks.MockRepository.GetAccountRepository();
            _mockCache = KRT.BANK.Tests.Mocks.MockRepository.GetCacheService();
            _mockPublisher = KRT.BANK.Tests.Mocks.MockRepository.GetPublisher();

            _accountService = new AccountService(
                _mockRepo.Object,
                _mockPublisher.Object,
                NullLogger<AccountService>.Instance,
                _mockCache.Object
            );
        }

        #region CreateAsync Tests

        [Fact]
        public async Task CreateAsync_WithValidData_ShouldCreateAccountAndReturnDto()
        {
            // Arrange
            var dto = new CreateAccountDto
            {
                Name = "Novo Cliente",
                CPF = "111.222.333-44"
            };

            // Act
            var result = await _accountService.CreateAsync(dto);

            // Assert
            result.Should().NotBeNull();
            result.Name.Should().Be("Novo Cliente");
            result.CPF.Should().Be("111.222.333-44");
            result.Status.Should().Be("Active");

            _mockRepo.Verify(x => x.CreateAsync(It.IsAny<Account>()), Times.Once);
            _mockPublisher.Verify(x => x.PublishAsync(It.IsAny<AccountCreatedEvent>(), "account.created"), Times.Once);
            _mockCache.Verify(x => x.RemoveAsync("accounts:all"), Times.Once);

            _mockCache.Verify(x => x.SetAsync(
                It.Is<string>(key => key.StartsWith("account:")),
                It.IsAny<Account>(),
                TimeSpan.FromHours(1)), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WithExistingCpf_ShouldThrowConflictException()
        {
            // Arrange
            var dto = new CreateAccountDto
            {
                Name = "João Silva",
                CPF = "123.456.789-00" 
            };

            // Act
            Func<Task> act = async () => await _accountService.CreateAsync(dto);

            // Assert
            await act.Should().ThrowAsync<ConflictException>()
                .WithMessage("CPF 123.456.789-00 already exists");

            _mockRepo.Verify(x => x.CreateAsync(It.IsAny<Account>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WithEmptyName_ShouldThrowAppException()
        {
            // Arrange
            var dto = new CreateAccountDto
            {
                Name = "",
                CPF = "111.222.333-44"
            };

            // Act
            Func<Task> act = async () => await _accountService.CreateAsync(dto);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .WithMessage("Holder name is required");
        }

        [Fact]
        public async Task CreateAsync_WithWhitespaceName_ShouldThrowAppException()
        {
            // Arrange
            var dto = new CreateAccountDto
            {
                Name = "   ",
                CPF = "111.222.333-44"
            };

            // Act
            Func<Task> act = async () => await _accountService.CreateAsync(dto);

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .WithMessage("Holder name is required");
        }

        [Fact]
        public async Task CreateAsync_WhenPublisherFails_ShouldStillCreateAccount()
        {
            // Arrange
            var dto = new CreateAccountDto
            {
                Name = "Cliente Com Falha",
                CPF = "555.666.777-88"
            };

            _mockPublisher.Setup(x => x.PublishAsync(It.IsAny<object>(), It.IsAny<string>()))
                .ThrowsAsync(new Exception("RabbitMQ connection failed"));

            // Act
            var result = await _accountService.CreateAsync(dto);

            // Assert
            result.Should().NotBeNull();
            result.Name.Should().Be("Cliente Com Falha");
            _mockRepo.Verify(x => x.CreateAsync(It.IsAny<Account>()), Times.Once);
        }

        #endregion

        #region GetByIdAsync Tests

        [Fact]
        public async Task GetByIdAsync_WithExistingId_ShouldReturnAccount()
        {
            // Arrange
            var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

            // Act
            var result = await _accountService.GetByIdAsync(id);

            // Assert
            result.Should().NotBeNull();
            result.Name.Should().Be("João Silva");
            result.CPF.Should().Be("123.456.789-00");
            result.Status.Should().Be("Active");

            _mockRepo.Verify(x => x.GetByIdAsync(id), Times.Once);
        }

        [Fact]
        public async Task GetByIdAsync_WithNonExistingId_ShouldThrowNotFoundException()
        {
            // Arrange
            var id = Guid.Parse("99999999-9999-9999-9999-999999999999");

            // Act
            Func<Task> act = async () => await _accountService.GetByIdAsync(id);

            // Assert
            await act.Should().ThrowAsync<NotFoundException>()
                .WithMessage($"Account with ID {id} not found");
        }

        [Fact]
        public async Task GetByIdAsync_ShouldReturnCachedAccount_WhenExistsInCache()
        {
            // Arrange
            var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var cachedAccount = new AccountReturnDto(id, "João Silva", "123.456.789-00", AccountStatus.Active);

            _mockCache.Setup(x => x.GetAsync<AccountReturnDto>($"account:{id}"))
                .ReturnsAsync(cachedAccount);

            // Act
            var result = await _accountService.GetByIdAsync(id);

            // Assert
            result.Should().NotBeNull();
            result.Name.Should().Be("João Silva");
            _mockRepo.Verify(x => x.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public async Task GetByIdAsync_WhenNotInCache_ShouldQueryDatabaseAndCache()
        {
            // Arrange
            var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

            _mockCache.Setup(x => x.GetAsync<AccountReturnDto>($"account:{id}"))
                .ReturnsAsync((AccountReturnDto)null);

            // Act
            var result = await _accountService.GetByIdAsync(id);

            // Assert
            result.Should().NotBeNull();
            _mockRepo.Verify(x => x.GetByIdAsync(id), Times.Once);

            _mockCache.Verify(x => x.SetAsync(
                $"account:{id}",
                It.IsAny<Account>(),
                TimeSpan.FromHours(1)), Times.Once);
        }

        #endregion

        #region GetAllAsync Tests

        [Fact]
        public async Task GetAllAsync_ShouldReturnAllAccounts()
        {
            // Act
            var result = await _accountService.GetAllAsync();

            // Assert
            result.Should().HaveCount(2);
            result.Should().Contain(x => x.Name == "João Silva");
            result.Should().Contain(x => x.Name == "Maria Santos");
        }

        [Fact]
        public async Task GetAllAsync_ShouldReturnCachedAccounts_WhenExistsInCache()
        {
            // Arrange
            var cachedAccounts = new List<AccountReturnDto>
            {
                new AccountReturnDto(Guid.NewGuid(), "Cliente Cache 1", "111.111.111-11", AccountStatus.Active),
                new AccountReturnDto(Guid.NewGuid(), "Cliente Cache 2", "222.222.222-22", AccountStatus.Inactive)
            };

            _mockCache.Setup(x => x.GetAsync<List<AccountReturnDto>>("accounts:all"))
                .ReturnsAsync(cachedAccounts);

            // Act
            var result = await _accountService.GetAllAsync();

            // Assert
            result.Should().HaveCount(2);
            result.Should().Contain(x => x.Name == "Cliente Cache 1");
            _mockRepo.Verify(x => x.GetAllAsync(), Times.Never);
        }

        [Fact]
        public async Task GetAllAsync_WhenNotInCache_ShouldQueryDatabaseAndCache()
        {
            // Arrange
            _mockCache.Setup(x => x.GetAsync<List<AccountReturnDto>>("accounts:all"))
                .ReturnsAsync((List<AccountReturnDto>)null);

            // Act
            var result = await _accountService.GetAllAsync();

            // Assert
            result.Should().HaveCount(2);
            _mockRepo.Verify(x => x.GetAllAsync(), Times.Once);
            _mockCache.Verify(x => x.SetAsync("accounts:all", It.IsAny<List<AccountReturnDto>>(), TimeSpan.FromMinutes(15)), Times.Once);
        }

        #endregion

        #region UpdateAsync Tests

        [Fact]
        public async Task UpdateAsync_WithValidData_ShouldUpdateAccount()
        {
            // Arrange
            var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var dto = new UpdateAccountDto
            {
                Name = "João Silva Atualizado",
                Status = AccountStatus.Inactive
            };

            // Act
            var result = await _accountService.UpdateAsync(id, dto);

            // Assert
            result.Should().NotBeNull();
            result.Name.Should().Be("João Silva Atualizado");
            result.Status.Should().Be("Inactive");

            _mockRepo.Verify(x => x.UpdateAsync(It.IsAny<Account>()), Times.Once);
            _mockPublisher.Verify(x => x.PublishAsync(It.IsAny<AccountUpdatedEvent>(), "account.updated"), Times.Once);
            _mockCache.Verify(x => x.RemoveAsync($"account:{id}"), Times.Once);
            _mockCache.Verify(x => x.RemoveAsync("accounts:all"), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_WithNonExistingId_ShouldThrowNotFoundException()
        {
            // Arrange
            var id = Guid.Parse("99999999-9999-9999-9999-999999999999");
            var dto = new UpdateAccountDto
            {
                Name = "Cliente Inexistente",
                Status = AccountStatus.Active
            };

            // Act
            Func<Task> act = async () => await _accountService.UpdateAsync(id, dto);

            // Assert
            await act.Should().ThrowAsync<NotFoundException>()
                .WithMessage($"Account with ID {id} not found");
        }

        [Fact]
        public async Task UpdateAsync_ShouldUpdateStatusCorrectly()
        {
            // Arrange
            var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var dto = new UpdateAccountDto
            {
                Name = "João Silva",
                Status = AccountStatus.Inactive
            };

            // Act
            var result = await _accountService.UpdateAsync(id, dto);

            // Assert
            result.Status.Should().Be("Inactive");
        }

        #endregion

        #region DeleteAsync Tests

        [Fact]
        public async Task DeleteAsync_WithExistingId_ShouldDeleteAccount()
        {
            // Arrange
            var id = Guid.Parse("22222222-2222-2222-2222-222222222222");

            // Act
            await _accountService.DeleteAsync(id);

            // Assert
            _mockRepo.Verify(x => x.DeleteAsync(It.IsAny<Account>()), Times.Once);
            _mockPublisher.Verify(x => x.PublishAsync(It.IsAny<AccountDeletedEvent>(), "account.deleted"), Times.Once);
            _mockCache.Verify(x => x.RemoveAsync($"account:{id}"), Times.Once);
            _mockCache.Verify(x => x.RemoveAsync("accounts:all"), Times.Once);
        }

        [Fact]
        public async Task DeleteAsync_WithNonExistingId_ShouldThrowNotFoundException()
        {
            // Arrange
            var id = Guid.Parse("99999999-9999-9999-9999-999999999999");

            // Act
            Func<Task> act = async () => await _accountService.DeleteAsync(id);

            // Assert
            await act.Should().ThrowAsync<NotFoundException>()
                .WithMessage($"Account with ID {id} not found");
        }

        #endregion

        #region GetByCpfAsync Tests

        [Fact]
        public async Task GetByCpfAsync_WithExistingCpf_ShouldReturnAccount()
        {
            // Arrange
            var cpf = "123.456.789-00";

            // Act
            var result = await _accountService.GetByCpfAsync(cpf);

            // Assert
            result.Should().NotBeNull();
            result.Name.Should().Be("João Silva");
            result.CPF.Should().Be("123.456.789-00");
        }

        [Fact]
        public async Task GetByCpfAsync_WithNonExistingCpf_ShouldThrowNotFoundException()
        {
            // Arrange
            var cpf = "000.000.000-00";

            // Act
            Func<Task> act = async () => await _accountService.GetByCpfAsync(cpf);

            // Assert
            await act.Should().ThrowAsync<NotFoundException>()
                .WithMessage($"Account with CPF {cpf} not found");
        }

        [Fact]
        public async Task GetByCpfAsync_WithFormattedCpf_ShouldFindAccount()
        {
            // Arrange
            var cpf = "123.456.789-00";

            // Act
            var result = await _accountService.GetByCpfAsync(cpf);

            // Assert
            result.Should().NotBeNull();
            result.CPF.Should().Be("123.456.789-00");
        }

        #endregion
    }
}
