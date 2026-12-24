using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Persistence.ConstraintErrorMappers;
using Persistence.Repositories;
using Persistence.UnitsOfWork;
using Persistence.Views;

namespace Persistence.DI;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddDatabase(configuration)
            .AddHealthCheck()
            .AddRepositories()
            .AddViews();

        return services;
    }

    private static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        return services;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        // Must be Scoped so repositories, transactions, and advisory locks share the same DbContext connection and change tracker per request.
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IConstraintErrorMapper, UniqueConstraintErrorMapper>();

        services.AddTransient<IUserRepository, UserRepository>();
        services.AddTransient<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddTransient<ILedgerRepository, LedgerRepository>();
        services.AddTransient<ITransactionRepository, TransactionRepository>();
        services.AddTransient<ICategoryRepository, CategoryRepository>();

        return services;
    }

    private static IServiceCollection AddViews(this IServiceCollection services)
    {
        services.AddTransient<IUserView, UserView>();
        services.AddTransient<ILedgerView, LedgerView>();
        services.AddTransient<ILedgerTransactionView, LedgerTransactionView>();

        return services;
    }

    private static IServiceCollection AddHealthCheck(this IServiceCollection services)
    {
        services.AddTransient<IDatabaseHealthChecker, DatabaseHealthChecker>();

        return services;
    }

    public static async Task ApplyMigrationsAsync(this IServiceProvider serviceProvider)
    {
        await using var scope = serviceProvider.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ApplicationDbContext>>();

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();

        logger.LogInformation("Found {Count} pending migration(s): {Migrations}", pending.Count, pending);

        // Called even with nothing pending: it throws when the model has changes that no migration covers.
        await db.Database.MigrateAsync();

        logger.LogInformation("Database is up to date.");
    }
}
