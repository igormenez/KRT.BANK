using KRT.BANK.Domain.Entities;
using KRT.BANK.Domain.Enums;
using KRT.BANK.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KRT.BANK.Tests.Fixtures
{
    public class DatabaseFixture : IDisposable
    {
        public AppDbContext Context { get; private set; }

        public DatabaseFixture()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            Context = new AppDbContext(options);
            SeedDatabase();
        }

        private void SeedDatabase()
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
                },
                new Account
                {
                    Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                    Name = "Pedro Oliveira",
                    CPF = "456.789.123-00",
                    Status = AccountStatus.Active
                }
            };

            Context.Accounts.AddRange(accounts);
            Context.SaveChanges();
        }

        public void Dispose()
        {
            Context.Dispose();
        }
    }
}
