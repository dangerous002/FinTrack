using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Demo;
using FinTrack.Application.Services;
using FinTrack.Domain.Forecasting;
using Microsoft.Extensions.DependencyInjection;

namespace FinTrack.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);
        services.AddTransient<IAccountService, AccountService>();
        services.AddTransient<ICategoryService, CategoryService>();
        services.AddTransient<ITransactionService, TransactionService>();
        services.AddTransient<IAnalyticsService, AnalyticsService>();
        services.AddTransient<INetWorthService, NetWorthService>();
        services.AddTransient<IDealService, DealService>();
        services.AddTransient<IPortfolioService, PortfolioService>();
        services.AddTransient<IGoalService, GoalService>();
        services.AddTransient<IAssetService, AssetService>();
        services.AddTransient<IForecastStrategy, AverageForecastStrategy>();
        services.AddTransient<IForecastService, ForecastService>();
        services.AddTransient<DemoDataSeeder>();

        // Сервисы (AccountService и др.) регистрируются здесь по мере появления.
        return services;
    }
}