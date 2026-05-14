using KRT.BANK.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KRT.BANK.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Account> Accounts { get; set; }
    }
}
