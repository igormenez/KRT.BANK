namespace KRT.BANK.Application.DTOs.Account;

public sealed class CreateAccountDto
{
    public required string Name { get; init; }

    public required string Cpf { get; init; }
}
