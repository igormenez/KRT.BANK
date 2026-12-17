using KRT.BANK.Domain.Enums;

namespace KRT.BANK.Application.DTOs.Account;

public sealed class UpdateAccountDto
{
    public required string Name { get; init; }

    public required AccountStatus Status { get; init; }
}
