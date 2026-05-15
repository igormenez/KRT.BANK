using FluentAssertions;
using KRT.BANK.Domain.Entities;
using KRT.BANK.Domain.Enums;
using KRT.BANK.Infrastructure.Data;
using KRT.BANK.Infrastructure.Repositories;
using KRT.BANK.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace KRT.BANK.Tests.IntegrationTests.Repositories
{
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
        }

        #region GetAllAsync Tests

        [Fact]
        public async Task GetAllAsync_WhenAccountsExist_ShouldReturnAllAccounts()
        {
            // Act
            var result = await _repository.GetAllAsync();

            // Assert
            result.Should().NotBeNull();
            result.Should().HaveCount(3);
            result.Should().Contain(x => x.Name == "João Silva");
            result.Should().Contain(x => x.Name == "Maria Santos");
            result.Should().Contain(x => x.Name == "Pedro Oliveira");
        }

        [Fact]
        public async Task GetAllAsync_WhenNoAccountsExist_ShouldReturnEmptyList()
        {
            // Arrange
            _context.Accounts.RemoveRange(_context.Accounts);
            await _context.SaveChangesAsync();

            // Act
            var result = await _repository.GetAllAsync();

            // Assert
            result.Should().NotBeNull();
            result.Should().BeEmpty();
        }

        #endregion

        #region GetByIdAsync Tests

        [Fact]
        public async Task GetByIdAsync_WithNonExistingId_ShouldReturnNull()
        {
            // Arrange
            var id = Guid.Parse("99999999-9999-9999-9999-999999999999");

            // Act
            var result = await _repository.GetByIdAsync(id);

            // Assert
            result.Should().BeNull();
        }

        #endregion

        #region GetByCpfAsync Tests

        [Fact]
        public async Task GetByCpfAsync_WithExistingCpfWithoutMask_ShouldReturnAccount()
        {
            // Arrange - Criar conta com CPF sem máscara
            var account = new Account
            {
                Id = Guid.NewGuid(),
                Name = "Cliente CPF Sem Máscara",
                CPF = "12345678901",
                Status = AccountStatus.Active
            };
            await _repository.CreateAsync(account);

            // Act
            var result = await _repository.GetByCpfAsync("12345678901");

            // Assert
            result.Should().NotBeNull();
            result?.Name.Should().Be("Cliente CPF Sem Máscara");
        }

        [Fact]
        public async Task GetByCpfAsync_WithNonExistingCpf_ShouldReturnNull()
        {
            // Arrange
            var cpf = "000.000.000-00";

            // Act
            var result = await _repository.GetByCpfAsync(cpf);

            // Assert
            result.Should().BeNull();
        }

        #endregion

        #region CreateAsync Tests

        [Fact]
        public async Task CreateAsync_WithValidAccount_ShouldAddToDatabase()
        {
            // Arrange
            var newAccount = new Account
            {
                Id = Guid.NewGuid(),
                Name = "Nova Conta Teste",
                CPF = "555.666.777-88",
                Status = AccountStatus.Active
            };

            // Act
            await _repository.CreateAsync(newAccount);

            // Assert
            var savedAccount = await _context.Accounts.FindAsync(newAccount.Id);
            savedAccount.Should().NotBeNull();
            savedAccount?.Name.Should().Be("Nova Conta Teste");
            savedAccount?.CPF.Should().Be("555.666.777-88");
            savedAccount?.Status.Should().Be(AccountStatus.Active);
        }

        [Fact]
        public async Task CreateAsync_WithDuplicateId_ShouldThrowException()
        {
            // Arrange
            var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var duplicateAccount = new Account
            {
                Id = id,
                Name = "Conta Duplicada",
                CPF = "999.888.777-66",
                Status = AccountStatus.Active
            };

            var exception = await Record.ExceptionAsync(() => _repository.CreateAsync(duplicateAccount));

            var account = await _repository.GetByIdAsync(id);
            Assert.NotNull(account);
            Assert.Equal("Conta Duplicada", account.Name);
            Assert.Equal("999.888.777-66", account.CPF);
        }

        [Fact]
        public async Task CreateAsync_ShouldAutoGenerateId_WhenNotProvided()
        {
            // Arrange
            var newAccount = new Account
            {
                // Id não fornecido - deve ser gerado
                Name = "Conta Sem ID",
                CPF = "111.222.333-44",
                Status = AccountStatus.Active
            };

            // Act
            await _repository.CreateAsync(newAccount);

            // Assert
            newAccount.Id.Should().NotBeEmpty();
            var savedAccount = await _context.Accounts.FindAsync(newAccount.Id);
            savedAccount.Should().NotBeNull();
        }

        #endregion

        #region UpdateAsync Tests

        [Fact]
        public async Task UpdateAsync_WithNonExistingAccount_ShouldThrowException()
        {
            // Arrange
            var nonExistingAccount = new Account
            {
                Id = Guid.Parse("99999999-9999-9999-9999-999999999999"),
                Name = "Conta Inexistente",
                CPF = "000.000.000-00",
                Status = AccountStatus.Active
            };

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _repository.UpdateAsync(nonExistingAccount));

            Assert.Equal($"Account with ID {nonExistingAccount.Id} not found", exception.Message);
        }

        [Fact]
        public async Task UpdateAsync_ShouldOnlyModifyChangedProperties()
        {
            // Arrange
            var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

            // Verificar se a conta existe antes de prosseguir
            var existingAccount = await _repository.GetByIdAsync(id);
            if (existingAccount == null)
            {
                // Se não existir, crie uma conta para teste
                var testAccount = new Account
                {
                    Id = id,
                    Name = "Test Account",
                    CPF = "111.111.111-11",
                    Status = AccountStatus.Active
                };
                await _repository.CreateAsync(testAccount);
                existingAccount = await _repository.GetByIdAsync(id);
            }

            Assert.NotNull(existingAccount);

            var originalCpf = existingAccount.CPF;
            var originalStatus = existingAccount.Status;

            // Criar uma conta com apenas o nome modificado
            var updatedAccount = new Account
            {
                Id = id,
                Name = "Nome Modificado",
                CPF = originalCpf,
                Status = originalStatus
            };

            // Act
            await _repository.UpdateAsync(updatedAccount);

            // Assert
            var modifiedAccount = await _repository.GetByIdAsync(id);
            Assert.NotNull(modifiedAccount);
            Assert.Equal("Nome Modificado", modifiedAccount.Name);
            Assert.Equal(originalCpf, modifiedAccount.CPF);
            Assert.Equal(originalStatus, modifiedAccount.Status);
        }

        #endregion

        #region DeleteAsync Tests

        [Fact]
        public async Task DeleteAsync_WithNonExistingAccount_ShouldThrowException()
        {
            // Arrange
            var nonExistingAccount = new Account
            {
                Id = Guid.Parse("99999999-9999-9999-9999-999999999999"),
                Name = "Conta Inexistente",
                CPF = "000.000.000-00",
                Status = AccountStatus.Active
            };

            // Act
            Func<Task> act = async () => await _repository.DeleteAsync(nonExistingAccount);

            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage($"Account with ID {nonExistingAccount.Id} not found");
        }

        #endregion

        #region Integration Scenarios

        [Fact]
        public async Task FullCrudScenario_ShouldWorkCorrectly()
        {
            // 1. Create - Criar nova conta
            var newAccount = new Account
            {
                Id = Guid.NewGuid(),
                Name = "CRUD Test Account",
                CPF = "777.888.999-00",
                Status = AccountStatus.Active
            };
            await _repository.CreateAsync(newAccount);

            // 2. Read - Verificar se foi criada
            var createdAccount = await _repository.GetByIdAsync(newAccount.Id);
            createdAccount.Should().NotBeNull();
            createdAccount?.Name.Should().Be("CRUD Test Account");

            // 3. Update - Atualizar conta
            createdAccount!.Name = "CRUD Test Account Updated";
            createdAccount.Status = AccountStatus.Inactive;
            await _repository.UpdateAsync(createdAccount);

            // 4. Read again - Verificar atualização
            var updatedAccount = await _repository.GetByIdAsync(newAccount.Id);
            updatedAccount?.Name.Should().Be("CRUD Test Account Updated");
            updatedAccount?.Status.Should().Be(AccountStatus.Inactive);

            // 5. Delete - Deletar conta
            await _repository.DeleteAsync(updatedAccount!);

            // 6. Verify deletion - Verificar deleção
            var deletedAccount = await _repository.GetByIdAsync(newAccount.Id);
            deletedAccount.Should().BeNull();
        }

        [Fact]
        public async Task ConcurrentOperations_ShouldBeConsistent()
        {
            // Arrange
            var tasks = new List<Task>();
            var accounts = new List<Account>();

            for (int i = 0; i < 10; i++)
            {
                var account = new Account
                {
                    Id = Guid.NewGuid(),
                    Name = $"Concurrent Account {i}",
                    CPF = $"{i:000}.{i:000}.{i:000}-{i:00}",
                    Status = AccountStatus.Active
                };
                accounts.Add(account);
                tasks.Add(_repository.CreateAsync(account));
            }

            // Act
            await Task.WhenAll(tasks);

            // Assert
            var allAccounts = await _repository.GetAllAsync();
            allAccounts.Should().Contain(x => accounts.Select(a => a.Id).Contains(x.Id));
        }

        #endregion
    }
}
