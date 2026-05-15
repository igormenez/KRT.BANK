using KRT.BANK.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KRT.BANK.Tests.Fixtures
{
    public static class TestDatabaseFactory
    {
        public static AppDbContext CreateInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .EnableSensitiveDataLogging()
                .Options;

            var context = new AppDbContext(options);
            return context;
        }

        public static async Task<AppDbContext> CreatePostgreSqlTestContainerAsync()
        {
            // Requer Testcontainers.PostgreSql
            // var container = new PostgreSqlBuilder()
            //     .WithImage("postgres:15-alpine")
            //     .WithDatabase("testdb")
            //     .WithUsername("testuser")
            //     .WithPassword("testpassword")
            //     .Build();
            // 
            // await container.StartAsync();
            // 
            // var options = new DbContextOptionsBuilder<AppDbContext>()
            //     .UseNpgsql(container.GetConnectionString())
            //     .Options;
            // 
            // return new AppDbContext(options);

            throw new NotImplementedException("Use InMemory para testes locais");
        }
    }
}
