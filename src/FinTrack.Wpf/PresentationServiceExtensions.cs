using FinTrack.Wpf.Services;
using FinTrack.Wpf.ViewModels;
using FinTrack.Wpf.ViewModels.Dashboard;
using Microsoft.Extensions.DependencyInjection;

namespace FinTrack.Wpf;

public static class PresentationServiceExtensions
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();

        services.AddTransient<DashboardViewModel>();
        services.AddTransient<AccountsViewModel>();
        services.AddTransient<TransactionsViewModel>();
        services.AddTransient<CategoriesViewModel>();
        services.AddTransient<InvestmentsViewModel>();
        services.AddTransient<GoalsViewModel>();
        services.AddTransient<AnalyticsViewModel>();
        services.AddTransient<AssetsViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddSingleton<PeriodSelectorViewModel>();
        services.AddTransient<NetWorthWidgetViewModel>();
        services.AddTransient<ExpensesByCategoryWidgetViewModel>();
        services.AddTransient<IncomeExpenseWidgetViewModel>();
        services.AddTransient<AccountsWidgetViewModel>();
        services.AddTransient<RecentTransactionsWidgetViewModel>();

        services.AddTransient<DemoDataViewModel>();

        services.AddTransient<AccountEditViewModel>();
        services.AddTransient<CategoryEditViewModel>();
        services.AddTransient<TransactionEditViewModel>();
        services.AddTransient<PortfolioEditViewModel>();
        services.AddTransient<PositionEditViewModel>();
        services.AddTransient<PriceEditViewModel>();
        services.AddTransient<DealEditViewModel>();
        services.AddTransient<GoalEditViewModel>();

        services.AddTransient<AssetEditViewModel>();
        services.AddTransient<SellAssetViewModel>();

        services.AddTransient<InvestmentsWidgetViewModel>();
        services.AddTransient<NetWorthHistoryWidgetViewModel>();
        services.AddTransient<ForecastWidgetViewModel>();
        services.AddTransient<GoalsWidgetViewModel>();
        services.AddTransient<AssetsWidgetViewModel>();

        services.AddSingleton<LoadErrorReporter>();
        services.AddSingleton<LoadTimingLogger>();

        return services;
    }
}