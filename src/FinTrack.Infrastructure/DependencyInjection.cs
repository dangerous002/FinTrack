using FinTrack.Application.Abstractions;
using FinTrack.Infrastructure.Persistence;
using FinTrack.Infrastructure.Platform;
using FinTrack.Infrastructure.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinTrack.Infrastructure;

public static class DependencyInjection
{
    /// <param name="databasePath">Путь к файлу базы; по умолчанию %LocalAppData%\FinTrack\fintrack.db.</param>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? databasePath = null)
    {
        var path = databasePath ?? DatabasePathProvider.GetDatabasePath();

        services.AddDbContextFactory<FinTrackDbContext>(options => options.UseSqlite($"Data Source={path}"));
        services.AddSingleton<IUnitOfWorkFactory, EfUnitOfWorkFactory>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<DbInitializer>();

        return services;
    }
}