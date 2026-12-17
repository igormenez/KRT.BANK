using KRT.BANK.Domain.Entities;
using KRT.BANK.Domain.Enums;
using KRT.BANK.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KRT.BANK.Tests.Fixtures;

public sealed class DatabaseFixture : IDisposable
{
    public AppDbContext Context { get; }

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
        Context.Accounts.AddRange(
            Account.Rehydrate(Guid.Parse("11111111-1111-1111-1111-111111111111"), "João Silva", "123.456.789-00", AccountStatus.Active),
            Account.Rehydrate(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Maria Santos", "987.654.321-00", AccountStatus.Inactive),
            Account.Rehydrate(Guid.Parse("33333333-3333-3333-3333-333333333333"), "Pedro Oliveira", "456.789.123-00", AccountStatus.Active));

        Context.SaveChanges();
    }

    public void Dispose()
    {
        Context.Dispose();
    }
}
