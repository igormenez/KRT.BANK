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
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace KRT.BANK.Tests.UnitTests.Application;

public class AccountServiceTests
{
    private readonly Mock<IAccountRepository> _mockRepo;
    private readonly Mock<ICacheService> _mockCache;
    private readonly Mock<IRabbitMqPublisher> _mockPublisher;
    private readonly AccountService _accountService;

    public AccountServiceTests()
    {
        _mockRepo = Mocks.MockRepository.GetAccountRepository();
        _mockCache = Mocks.MockRepository.GetCacheService();
        _mockPublisher = Mocks.MockRepository.GetPublisher();

        _accountService = new AccountService(
            _mockRepo.Object,
            _mockPublisher.Object,
            NullLogger<AccountService>.Instance,
            _mockCache.Object);
    }

    [Fact]
    public async Task CreateAsync_WithValidData_ShouldCreateAccountAndReturnDto()
    {
        var dto = new CreateAccountDto
        {
            Name = "Novo Cliente",
            Cpf = "111.222.333-44"
        };

        var result = await _accountService.CreateAsync(dto);

        result.Should().NotBeNull();
        result.Name.Should().Be("Novo Cliente");
        result.Cpf.Should().Be("111.222.333-44");
        result.Status.Should().Be("Active");

        _mockRepo.Verify(x => x.CreateAsync(It.IsAny<Account>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockPublisher.Verify(x => x.PublishAsync(It.IsAny<AccountCreatedEvent>(), "account.created", It.IsAny<CancellationToken>()), Times.Once);
        _mockCache.Verify(x => x.RemoveAsync("accounts:all", It.IsAny<CancellationToken>()), Times.Once);
        _mockCache.Verify(x => x.SetAsync(
            It.Is<string>(key => key.StartsWith("account:")),
            It.IsAny<AccountReturnDto>(),
            TimeSpan.FromHours(1),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithExistingCpf_ShouldThrowConflictException()
    {
        var dto = new CreateAccountDto
        {
            Name = "João Silva",
            Cpf = "123.456.789-00"
        };

        var act = async () => await _accountService.CreateAsync(dto);

        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("CPF 123.456.789-00 already exists");

        _mockRepo.Verify(x => x.CreateAsync(It.IsAny<Account>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WithEmptyName_ShouldThrowAppException()
    {
        var dto = new CreateAccountDto
        {
            Name = "",
            Cpf = "111.222.333-44"
        };

        var act = async () => await _accountService.CreateAsync(dto);

        await act.Should().ThrowAsync<AppException>()
            .WithMessage("Holder name is required");
    }

    [Fact]
    public async Task CreateAsync_WithWhitespaceName_ShouldThrowAppException()
    {
        var dto = new CreateAccountDto
        {
            Name = "   ",
            Cpf = "111.222.333-44"
        };

        var act = async () => await _accountService.CreateAsync(dto);

        await act.Should().ThrowAsync<AppException>()
            .WithMessage("Holder name is required");
    }

    [Fact]
    public async Task CreateAsync_WhenPublisherFails_ShouldStillCreateAccount()
    {
        var dto = new CreateAccountDto
        {
            Name = "Cliente Com Falha",
            Cpf = "555.666.777-88"
        };

        _mockPublisher
            .Setup(x => x.PublishAsync(It.IsAny<AccountCreatedEvent>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("RabbitMQ connection failed"));

        var result = await _accountService.CreateAsync(dto);

        result.Should().NotBeNull();
        result.Name.Should().Be("Cliente Com Falha");
        _mockRepo.Verify(x => x.CreateAsync(It.IsAny<Account>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WithExistingId_ShouldReturnAccount()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

        var result = await _accountService.GetByIdAsync(id);

        result.Should().NotBeNull();
        result.Name.Should().Be("João Silva");
        result.Cpf.Should().Be("123.456.789-00");
        result.Status.Should().Be("Active");
        _mockRepo.Verify(x => x.GetByIdAsync(id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistingId_ShouldThrowNotFoundException()
    {
        var id = Guid.Parse("99999999-9999-9999-9999-999999999999");

        var act = async () => await _accountService.GetByIdAsync(id);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"Account with ID {id} not found");
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnCachedAccount_WhenExistsInCache()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var cachedAccount = new AccountReturnDto(id, "João Silva", "123.456.789-00", AccountStatus.Active);

        _mockCache.Setup(x => x.GetAsync<AccountReturnDto>($"account:{id}", It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedAccount);

        var result = await _accountService.GetByIdAsync(id);

        result.Should().NotBeNull();
        result.Name.Should().Be("João Silva");
        _mockRepo.Verify(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotInCache_ShouldQueryDatabaseAndCache()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

        _mockCache.Setup(x => x.GetAsync<AccountReturnDto>($"account:{id}", It.IsAny<CancellationToken>()))
            .ReturnsAsync((AccountReturnDto?)null);

        var result = await _accountService.GetByIdAsync(id);

        result.Should().NotBeNull();
        _mockRepo.Verify(x => x.GetByIdAsync(id, It.IsAny<CancellationToken>()), Times.Once);
        _mockCache.Verify(x => x.SetAsync(
            $"account:{id}",
            It.IsAny<AccountReturnDto>(),
            TimeSpan.FromHours(1),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllAccounts()
    {
        var result = await _accountService.GetAllAsync();

        result.Should().HaveCount(2);
        result.Should().Contain(x => x.Name == "João Silva");
        result.Should().Contain(x => x.Name == "Maria Santos");
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnCachedAccounts_WhenExistsInCache()
    {
        var cachedAccounts = new List<AccountReturnDto>
        {
            new(Guid.NewGuid(), "Cliente Cache 1", "111.111.111-11", AccountStatus.Active),
            new(Guid.NewGuid(), "Cliente Cache 2", "222.222.222-22", AccountStatus.Inactive)
        };

        _mockCache.Setup(x => x.GetAsync<List<AccountReturnDto>>("accounts:all", It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedAccounts);

        var result = await _accountService.GetAllAsync();

        result.Should().HaveCount(2);
        result.Should().Contain(x => x.Name == "Cliente Cache 1");
        _mockRepo.Verify(x => x.GetAllAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAllAsync_WhenNotInCache_ShouldQueryDatabaseAndCache()
    {
        _mockCache.Setup(x => x.GetAsync<List<AccountReturnDto>>("accounts:all", It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<AccountReturnDto>?)null);

        var result = await _accountService.GetAllAsync();

        result.Should().HaveCount(2);
        _mockRepo.Verify(x => x.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockCache.Verify(x => x.SetAsync("accounts:all", It.IsAny<List<AccountReturnDto>>(), TimeSpan.FromMinutes(15), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WithValidData_ShouldUpdateAccount()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var dto = new UpdateAccountDto
        {
            Name = "João Silva Atualizado",
            Status = AccountStatus.Inactive
        };

        var result = await _accountService.UpdateAsync(id, dto);

        result.Should().NotBeNull();
        result.Name.Should().Be("João Silva Atualizado");
        result.Status.Should().Be("Inactive");
        _mockRepo.Verify(x => x.UpdateAsync(It.IsAny<Account>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockPublisher.Verify(x => x.PublishAsync(It.IsAny<AccountUpdatedEvent>(), "account.updated", It.IsAny<CancellationToken>()), Times.Once);
        _mockCache.Verify(x => x.RemoveAsync($"account:{id}", It.IsAny<CancellationToken>()), Times.Once);
        _mockCache.Verify(x => x.RemoveAsync("accounts:all", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WithNonExistingId_ShouldThrowNotFoundException()
    {
        var id = Guid.Parse("99999999-9999-9999-9999-999999999999");
        var dto = new UpdateAccountDto
        {
            Name = "Cliente Inexistente",
            Status = AccountStatus.Active
        };

        var act = async () => await _accountService.UpdateAsync(id, dto);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"Account with ID {id} not found");
    }

    [Fact]
    public async Task DeleteAsync_WithExistingId_ShouldDeleteAccount()
    {
        var id = Guid.Parse("22222222-2222-2222-2222-222222222222");

        await _accountService.DeleteAsync(id);

        _mockRepo.Verify(x => x.DeleteAsync(It.IsAny<Account>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockPublisher.Verify(x => x.PublishAsync(It.IsAny<AccountDeletedEvent>(), "account.deleted", It.IsAny<CancellationToken>()), Times.Once);
        _mockCache.Verify(x => x.RemoveAsync($"account:{id}", It.IsAny<CancellationToken>()), Times.Once);
        _mockCache.Verify(x => x.RemoveAsync("accounts:all", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WithNonExistingId_ShouldThrowNotFoundException()
    {
        var id = Guid.Parse("99999999-9999-9999-9999-999999999999");

        var act = async () => await _accountService.DeleteAsync(id);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"Account with ID {id} not found");
    }

    [Fact]
    public async Task GetByCpfAsync_WithExistingCpf_ShouldReturnAccount()
    {
        var result = await _accountService.GetByCpfAsync("123.456.789-00");

        result.Should().NotBeNull();
        result.Name.Should().Be("João Silva");
        result.Cpf.Should().Be("123.456.789-00");
    }

    [Fact]
    public async Task GetByCpfAsync_WithNonExistingCpf_ShouldThrowNotFoundException()
    {
        const string cpf = "000.000.000-00";

        var act = async () => await _accountService.GetByCpfAsync(cpf);

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"Account with CPF {cpf} not found");
    }
}
