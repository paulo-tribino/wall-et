using Application.Abstractions.Database;
using Application.Abstractions.Repositories;
using Application.Abstractions.Views;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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

        return services;
    }

    private static IServiceCollection AddViews(this IServiceCollection services)
    {
        services.AddTransient<IUserView, UserView>();
        services.AddTransient<ILedgerView, LedgerView>();

        return services;
    }

    private static IServiceCollection AddHealthCheck(this IServiceCollection services)
    {
        services.AddTransient<IDatabaseHealthChecker, DatabaseHealthChecker>();

        return services;
    }
}
