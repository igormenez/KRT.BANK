using FluentValidation;
using FluentValidation.AspNetCore;
using KRT.BANK.Application.Interfaces.Services;
using KRT.BANK.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace KRT.BANK.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAccountService, AccountService>();
        services.AddFluentValidationAutoValidation();
        services.AddValidatorsFromAssemblyContaining<AccountService>();

        return services;
    }
}
