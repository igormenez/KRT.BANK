using KRT.BANK.Domain.Enums;

namespace KRT.BANK.Domain.Entities;

public class Account
{
    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Cpf { get; private set; } = string.Empty;

    public AccountStatus Status { get; private set; }

    private Account()
    {
    }

    internal Account(Guid id, string name, string cpf, AccountStatus status)
    {
        Id = id;
        Name = name;
        Cpf = cpf;
        Status = status;
    }

    public static Account Create(string name, string cpf)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(cpf);

        return Rehydrate(Guid.NewGuid(), name, cpf, AccountStatus.Active);
    }

    public static Account Rehydrate(Guid id, string name, string cpf, AccountStatus status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(cpf);

        return new Account(id, name.Trim(), cpf.Trim(), status);
    }

    public void Update(string name, AccountStatus status)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Invalid account status.");
        }

        Name = name.Trim();
        Status = status;
    }
}
