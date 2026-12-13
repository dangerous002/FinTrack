using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using FinTrack.Application.Services;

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

        // Сервисы (AccountService и др.) регистрируются здесь по мере появления.
        return services;
    }
}