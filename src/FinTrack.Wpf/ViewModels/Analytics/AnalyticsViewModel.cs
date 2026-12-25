using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Forecasting;
using FinTrack.Wpf.Charts;
using FinTrack.Wpf.Formatting;
using FinTrack.Wpf.ViewModels.Dashboard;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Всё, что показывает экран «Аналитика» за выбранный период.</summary>
public sealed record AnalyticsReport(
    decimal Income,
    decimal Expenses,
    decimal Balance,
    decimal? ExpensesChangePercent,
    string ExpensesTrendText,
    decimal ForecastTotal,
    string ForecastCaption,
    LineChartModel NetWorthChart,
    bool HasNetWorthData,
    BarChartModel IncomeExpenseChart,
    bool HasIncomeExpenseData,
    ISeries[] ExpenseDonut,
    IReadOnlyList<CategoryExpenseDto> ExpenseCategories,
    bool HasExpenses,
    IReadOnlyList<ForecastItemDto> ForecastItems,
    bool HasForecast)
{
    /// <summary>Пустой отчёт до первой загрузки: привязкам есть к чему обращаться.</summary>
    public static AnalyticsReport Empty { get; } = new(
        0m, 0m, 0m, null, string.Empty, 0m, string.Empty,
        new LineChartModel([], [], []), false,
        new BarChartModel([], [], []), false,
        [], [], false,
        [], false);
}

/// <summary>Экран «Аналитика»: показатели периода, динамика капитала, доходы и расходы, категории, прогноз.</summary>
public sealed class AnalyticsViewModel : PageViewModelBase
{
    #region Fields
    private readonly IAnalyticsService _analytics;
    private readonly INetWorthService _netWorth;
    private readonly IForecastService _forecast;
    private readonly IForecastStrategy _strategy;
    private readonly IClock _clock;

    private AnalyticsReport _report = AnalyticsReport.Empty;
    #endregion

    #region Constructor
    public AnalyticsViewModel(
    IAnalyticsService analytics,
    INetWorthService netWorth,
    IForecastService forecast,
    IForecastStrategy strategy,
    PeriodSelectorViewModel period,
    IClock clock,
    IMessenger messenger)
    : base("Аналитика")
    {
        _analytics = analytics;
        _netWorth = netWorth;
        _forecast = forecast;
        _strategy = strategy;
        _clock = clock;
        Period = period;

        ReloadOn<PeriodChanged>(messenger);
        ReloadOn<TransactionsChanged>(messenger);
        ReloadOn<CategoriesChanged>(messenger);
        ReloadOn<AccountsChanged>(messenger);
        ReloadOn<InvestmentsChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Properties
    /// <summary>Тот же выбор периода, что и на главной: период общий для всего приложения.</summary>
    public PeriodSelectorViewModel Period { get; }

    public AnalyticsReport Report
    {
        get => _report;
        private set => SetProperty(ref _report, value);
    }
    #endregion

    #region Methods
    protected override async Task<Action> LoadCoreAsync()
    {
        var period = Period.Current;
        var today = _clock.Today;

        // Запросы независимы, поэтому идут параллельно.
        var totalsTask = _analytics.GetMonthlyTotalsAsync(period);
        var breakdownTask = _analytics.GetExpensesByCategoryAsync(period);
        var historyTask = _netWorth.GetHistoryAsync(period, today);
        var forecastTask = _forecast.GetNextMonthExpensesAsync(today);
        await Task.WhenAll(totalsTask, breakdownTask, historyTask, forecastTask);

        var totals = await totalsTask;
        var breakdown = await breakdownTask;
        var history = await historyTask;
        var forecast = await forecastTask;

        // Графики создаются в apply-действии: оно выполняется на потоке интерфейса.
        return () => Report = BuildReport(period, totals, breakdown, history, forecast);
    }

    private AnalyticsReport BuildReport(
        Domain.ValueObjects.Period period,
        IReadOnlyList<MonthlyTotalsDto> totals,
        ExpenseBreakdownDto breakdown,
        IReadOnlyList<NetWorthPointDto> history,
        ExpenseForecastDto forecast)
    {
        // Окно месяцев шире периода (6 или 12 месяцев), а показатели нужны только за сам период.
        var income = totals
            .Where(t => t.Month >= period.Start && t.Month <= period.End)
            .Sum(t => t.Income);

        var hasForecast = forecast.Total > 0m;

        return new AnalyticsReport(
            Income: income,
            Expenses: breakdown.Total,
            Balance: income - breakdown.Total,
            ExpensesChangePercent: breakdown.ChangePercent,
            ExpensesTrendText: breakdown.ChangePercent is { } percent
                ? $"{TextFormats.Percent(percent)} {TextFormats.ComparedToPrevious(period.Kind)}"
                : string.Empty,
            ForecastTotal: forecast.Total,
            ForecastCaption: hasForecast
                ? $"{ForecastWidgetViewModel.FormatMonth(forecast.Month)} · {_strategy.Name}"
                : "Пока мало данных для прогноза",
            NetWorthChart: ChartFactory.CreateNetWorthLine(history),
            HasNetWorthData: history.Any(p => p.Value != 0m),
            IncomeExpenseChart: ChartFactory.CreateIncomeExpenseBars(totals),
            HasIncomeExpenseData: totals.Any(t => t.Income > 0m || t.Expense > 0m),
            ExpenseDonut: ChartFactory.CreateExpenseDonut(breakdown),
            ExpenseCategories: breakdown.Categories,
            HasExpenses: breakdown.Total > 0m,
            ForecastItems: forecast.Items,
            HasForecast: hasForecast);
    } 
    #endregion
}