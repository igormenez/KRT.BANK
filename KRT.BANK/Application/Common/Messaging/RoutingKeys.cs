namespace KRT.BANK.Application.Common.Messaging;

public static class RoutingKeys
{
    public const string AccountCreated = "account.created";
    public const string AccountUpdated = "account.updated";
    public const string AccountDeleted = "account.deleted";

    public static readonly string[] All =
    [
        AccountCreated,
        AccountUpdated,
        AccountDeleted
    ];
}
