using FluentValidation;
using KRT.BANK.Application.DTOs.Account;

namespace KRT.BANK.Application.Validators;

public sealed class UpdateAccountDtoValidator : AbstractValidator<UpdateAccountDto>
{
    public UpdateAccountDtoValidator()
    {
        RuleFor(dto => dto.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(dto => dto.Status)
            .IsInEnum();
    }
}
