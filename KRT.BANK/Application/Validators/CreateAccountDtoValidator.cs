using FluentValidation;
using KRT.BANK.Application.DTOs.Account;

namespace KRT.BANK.Application.Validators;

public sealed class CreateAccountDtoValidator : AbstractValidator<CreateAccountDto>
{
    public CreateAccountDtoValidator()
    {
        RuleFor(dto => dto.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(dto => dto.Cpf)
            .NotEmpty()
            .MaximumLength(14)
            .Matches(@"^\d{3}\.?\d{3}\.?\d{3}-?\d{2}$")
            .WithMessage("CPF must contain 11 digits, with or without punctuation.");
    }
}
