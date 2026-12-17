using KRT.BANK.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KRT.BANK.Tests.Fixtures;

public static class TestDatabaseFactory
{
    public static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;

        return new AppDbContext(options);
    }
}
