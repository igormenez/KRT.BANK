using KRT.BANK.Application.Interfaces.Cache;
using KRT.BANK.Application.Interfaces.Messaging;
using KRT.BANK.Application.Interfaces.Repositories;
using KRT.BANK.Infrastructure.Cache;
using KRT.BANK.Infrastructure.Data;
using KRT.BANK.Infrastructure.Messaging;
using KRT.BANK.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace KRT.BANK.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        services.AddOptions<RabbitMqSettings>()
            .Bind(configuration.GetSection(RabbitMqSettings.SectionName))
            .Validate(settings => settings.IsValid, "RabbitMQ settings are incomplete.")
            .ValidateOnStart();

        services.AddSingleton<IRabbitMqConnectionManager, RabbitMqConnectionManager>();
        services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();
        services.AddHostedService<RabbitMqInitializer>();
        services.AddScoped<IAccountRepository, AccountRepository>();

        var redisConnection = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("Connection string 'Redis' was not found.");

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
            options.InstanceName = "KRTBank_";
        });
        services.AddScoped<ICacheService, RedisCacheService>();

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>("postgres");

        return services;
    }

    public static async Task MigrateDatabaseAsync(this WebApplication app, CancellationToken cancellationToken = default)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseMigration");

        const int maxAttempts = 10;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync(cancellationToken);
                logger.LogInformation("Database migrated successfully");
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                logger.LogWarning(ex, "Database is not ready (attempt {Attempt}/{MaxAttempts}). Retrying", attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
        }
    }
}
