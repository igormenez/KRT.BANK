namespace KRT.BANK.Application.Common;

public static class CacheKeys
{
    public const string AllAccounts = "accounts:all";

    public static string AccountById(Guid id) => $"account:{id}";

    public static string AccountByCpf(string cpf) => $"account:{cpf}";
}
