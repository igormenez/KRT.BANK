using FluentAssertions;
using KRT.BANK.Domain.Entities;
using KRT.BANK.Domain.Enums;
using KRT.BANK.Infrastructure.Data;
using KRT.BANK.Infrastructure.Repositories;
using KRT.BANK.Tests.Fixtures;

namespace KRT.BANK.Tests.IntegrationTests.Repositories;

public class AccountRepositoryIntegrationTests : IClassFixture<DatabaseFixture>, IDisposable
{
    private readonly AppDbContext _context;
    private readonly AccountRepository _repository;

    public AccountRepositoryIntegrationTests(DatabaseFixture fixture)
    {
        _context = fixture.Context;
        _repository = new AccountRepository(_context);
    }

    public void Dispose()
    {
        _context.Accounts.RemoveRange(_context.Accounts);
        _context.SaveChanges();
        _context.Accounts.AddRange(
            Account.Rehydrate(Guid.Parse("11111111-1111-1111-1111-111111111111"), "João Silva", "123.456.789-00", AccountStatus.Active),
            Account.Rehydrate(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Maria Santos", "987.654.321-00", AccountStatus.Inactive),
            Account.Rehydrate(Guid.Parse("33333333-3333-3333-3333-333333333333"), "Pedro Oliveira", "456.789.123-00", AccountStatus.Active));
        _context.SaveChanges();
    }

    [Fact]
    public async Task GetAllAsync_WhenAccountsExist_ShouldReturnAllAccounts()
    {
        var result = await _repository.GetAllAsync();

        result.Should().NotBeNull();
        result.Should().HaveCount(3);
        result.Should().Contain(x => x.Name == "João Silva");
        result.Should().Contain(x => x.Name == "Maria Santos");
        result.Should().Contain(x => x.Name == "Pedro Oliveira");
    }

    [Fact]
    public async Task GetAllAsync_WhenNoAccountsExist_ShouldReturnEmptyList()
    {
        _context.Accounts.RemoveRange(_context.Accounts);
        await _context.SaveChangesAsync();

        var result = await _repository.GetAllAsync();

        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistingId_ShouldReturnNull()
    {
        var result = await _repository.GetByIdAsync(Guid.Parse("99999999-9999-9999-9999-999999999999"));

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByCpfAsync_WithExistingCpfWithoutMask_ShouldReturnAccount()
    {
        var account = Account.Create("Cliente CPF Sem Máscara", "12345678901");
        await _repository.CreateAsync(account);

        var result = await _repository.GetByCpfAsync("12345678901");

        result.Should().NotBeNull();
        result!.Name.Should().Be("Cliente CPF Sem Máscara");
    }

    [Fact]
    public async Task GetByCpfAsync_WithNonExistingCpf_ShouldReturnNull()
    {
        var result = await _repository.GetByCpfAsync("000.000.000-00");

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_WithValidAccount_ShouldAddToDatabase()
    {
        var newAccount = Account.Create("Nova Conta Teste", "555.666.777-88");

        await _repository.CreateAsync(newAccount);

        var savedAccount = await _context.Accounts.FindAsync(newAccount.Id);
        savedAccount.Should().NotBeNull();
        savedAccount!.Name.Should().Be("Nova Conta Teste");
        savedAccount.Cpf.Should().Be("555.666.777-88");
        savedAccount.Status.Should().Be(AccountStatus.Active);
    }

    [Fact]
    public async Task CreateAsync_ShouldAutoGenerateId_WhenNotProvided()
    {
        var newAccount = Account.Create("Conta Sem ID", "111.222.333-44");

        await _repository.CreateAsync(newAccount);

        newAccount.Id.Should().NotBeEmpty();
        var savedAccount = await _context.Accounts.FindAsync(newAccount.Id);
        savedAccount.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateAsync_WithNonExistingAccount_ShouldThrowException()
    {
        var nonExistingAccount = Account.Rehydrate(
            Guid.Parse("99999999-9999-9999-9999-999999999999"),
            "Conta Inexistente",
            "000.000.000-00",
            AccountStatus.Active);

        var act = async () => await _repository.UpdateAsync(nonExistingAccount);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"Account with ID {nonExistingAccount.Id} not found");
    }

    [Fact]
    public async Task UpdateAsync_ShouldOnlyModifyChangedProperties()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var existingAccount = await _repository.GetByIdAsync(id);
        existingAccount.Should().NotBeNull();

        existingAccount!.Update("Nome Modificado", existingAccount.Status);
        await _repository.UpdateAsync(existingAccount);

        var modifiedAccount = await _repository.GetByIdAsync(id);
        modifiedAccount.Should().NotBeNull();
        modifiedAccount!.Name.Should().Be("Nome Modificado");
        modifiedAccount.Cpf.Should().Be("123.456.789-00");
    }

    [Fact]
    public async Task DeleteAsync_WithNonExistingAccount_ShouldThrowException()
    {
        var nonExistingAccount = Account.Rehydrate(
            Guid.Parse("99999999-9999-9999-9999-999999999999"),
            "Conta Inexistente",
            "000.000.000-00",
            AccountStatus.Active);

        var act = async () => await _repository.DeleteAsync(nonExistingAccount);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"Account with ID {nonExistingAccount.Id} not found");
    }

    [Fact]
    public async Task FullCrudScenario_ShouldWorkCorrectly()
    {
        var newAccount = Account.Create("CRUD Test Account", "777.888.999-00");
        await _repository.CreateAsync(newAccount);

        var createdAccount = await _repository.GetByIdAsync(newAccount.Id);
        createdAccount.Should().NotBeNull();
        createdAccount!.Name.Should().Be("CRUD Test Account");

        createdAccount.Update("CRUD Test Account Updated", AccountStatus.Inactive);
        await _repository.UpdateAsync(createdAccount);

        var updatedAccount = await _repository.GetByIdAsync(newAccount.Id);
        updatedAccount!.Name.Should().Be("CRUD Test Account Updated");
        updatedAccount.Status.Should().Be(AccountStatus.Inactive);

        await _repository.DeleteAsync(updatedAccount);

        var deletedAccount = await _repository.GetByIdAsync(newAccount.Id);
        deletedAccount.Should().BeNull();
    }
}
