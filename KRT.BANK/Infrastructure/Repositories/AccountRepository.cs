using KRT.BANK.Application.Interfaces.Repositories;
using KRT.BANK.Domain.Entities;
using KRT.BANK.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KRT.BANK.Infrastructure.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly AppDbContext _context;

        public AccountRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Account>> GetAllAsync()
        {
            return await _context.Accounts.ToListAsync();
        }

        public async Task<Account?> GetByIdAsync(Guid id)
        {
            return await _context.Accounts
                .AsNoTracking()  
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<Account?> GetByCpfAsync(string cpf)
        {
            return await _context.Accounts
                .AsNoTracking() 
                .FirstOrDefaultAsync(x => x.CPF == cpf);
        }

        public async Task CreateAsync(Account account)
        {
            await _context.Accounts.AddAsync(account);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Account account)
        {
            var existingAccount = await _context.Accounts.FindAsync(account.Id);
            if (existingAccount == null)
            {
                throw new InvalidOperationException($"Account with ID {account.Id} not found");
            }

            existingAccount.Name = account.Name;
            existingAccount.Status = account.Status;

            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Account account)
        {
            var existingAccount = await _context.Accounts.FindAsync(account.Id);
            if (existingAccount == null)
            {
                throw new InvalidOperationException($"Account with ID {account.Id} not found");
            }

            _context.Accounts.Remove(existingAccount);
            await _context.SaveChangesAsync();
        }
    }
}
