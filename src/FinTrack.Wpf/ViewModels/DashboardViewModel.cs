using CommunityToolkit.Mvvm.Input;
using FinTrack.Domain.Entities;
using FinTrack.Wpf.Services;
using FinTrack.Wpf.ViewModels.Dashboard;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Главная страница: выбор периода и виджеты со сводкой.</summary>
public sealed class DashboardViewModel : PageViewModelBase
{
    private readonly IDialogService _dialogs;

    public DashboardViewModel(
          PeriodSelectorViewModel period,
          NetWorthWidgetViewModel netWorth,
          ExpensesByCategoryWidgetViewModel expenses,
          IncomeExpenseWidgetViewModel incomeExpense,
          AccountsWidgetViewModel accounts,
          RecentTransactionsWidgetViewModel recentTransactions,
          InvestmentsWidgetViewModel investments,
          NetWorthHistoryWidgetViewModel netWorthHistory,
          ForecastWidgetViewModel forecast,
          GoalsWidgetViewModel goals,
          IDialogService dialogs,
          AssetsWidgetViewModel assets)
          : base("Главная")
    {
        Period = period;
        NetWorth = netWorth;
        Expenses = expenses;
        IncomeExpense = incomeExpense;
        Accounts = accounts;
        RecentTransactions = recentTransactions;
        Investments = investments;
        NetWorthHistory = netWorthHistory;
        Forecast = forecast;
        Goals = goals;
        _dialogs = dialogs;
        Assets = assets;

        AddTransactionCommand = new AsyncRelayCommand(AddTransactionAsync);
    }

    public AssetsWidgetViewModel Assets { get; }

    public NetWorthHistoryWidgetViewModel NetWorthHistory { get; }

    public ForecastWidgetViewModel Forecast { get; }

    public GoalsWidgetViewModel Goals { get; }

    public InvestmentsWidgetViewModel Investments { get; }

    public PeriodSelectorViewModel Period { get; }

    public NetWorthWidgetViewModel NetWorth { get; }

    public ExpensesByCategoryWidgetViewModel Expenses { get; }

    public IncomeExpenseWidgetViewModel IncomeExpense { get; }

    public AccountsWidgetViewModel Accounts { get; }

    public RecentTransactionsWidgetViewModel RecentTransactions { get; }

    public IAsyncRelayCommand AddTransactionCommand { get; }

    private async Task AddTransactionAsync()
    {
        // Результат диалога не нужен: после сохранения придёт TransactionsChanged, и виджеты обновятся сами.
        await _dialogs.ShowDialogAsync<TransactionEditViewModel>();
    }
}