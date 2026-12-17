using KRT.BANK.Application.Interfaces.Repositories;
using KRT.BANK.Domain.Entities;
using KRT.BANK.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace KRT.BANK.Infrastructure.Repositories;

public sealed class AccountRepository : IAccountRepository
{
    private readonly AppDbContext _context;

    public AccountRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Account>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Accounts
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(account => account.Id == id, cancellationToken);
    }

    public Task<Account?> GetByCpfAsync(string cpf, CancellationToken cancellationToken = default)
    {
        return _context.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(account => account.Cpf == cpf, cancellationToken);
    }

    public async Task CreateAsync(Account account, CancellationToken cancellationToken = default)
    {
        _context.Accounts.Add(account);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Account account, CancellationToken cancellationToken = default)
    {
        var existingAccount = await _context.Accounts.FindAsync([account.Id], cancellationToken)
            ?? throw new InvalidOperationException($"Account with ID {account.Id} not found");

        existingAccount.Update(account.Name, account.Status);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Account account, CancellationToken cancellationToken = default)
    {
        var existingAccount = await _context.Accounts.FindAsync([account.Id], cancellationToken)
            ?? throw new InvalidOperationException($"Account with ID {account.Id} not found");

        _context.Accounts.Remove(existingAccount);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
