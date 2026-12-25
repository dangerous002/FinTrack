using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Forecasting;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Services;

// Правило 11: прогноз расходов по категории — среднее за три последних завершённых месяца.
public class ForecastServiceTests
{
    // Подставная стратегия: запоминает ряд, который ей передал сервис, и возвращает заданное число.
    private sealed class RecordingStrategy(decimal result) : IForecastStrategy
    {
        public List<IReadOnlyList<decimal>> Series { get; } = [];

        public string Name => "Подставная";

        public decimal Forecast(IReadOnlyList<decimal> monthlyAmounts)
        {
            Series.Add(monthlyAmounts.ToList());
            return result;
        }
    }

    private static readonly DateOnly Today = new(2026, 11, 20);   // текущий месяц — ноябрь

    private readonly FakeUnitOfWorkFactory _factory = new();
    private int _nextId = 1;

    public ForecastServiceTests()
    {
        _factory.Data.Accounts.Add(new Account { Id = 1, Name = "Карта", Type = AccountType.Debit, InitialBalance = 0m });
        _factory.Data.Categories.AddRange(
        [
            new Category { Id = 10, Name = "Питание", Kind = CategoryKind.Expense, Color = "#2F5FD0" },
            new Category { Id = 11, Name = "Продукты", Kind = CategoryKind.Expense, Color = "#2F5FD0", ParentId = 10 },
            new Category { Id = 12, Name = "Транспорт", Kind = CategoryKind.Expense, Color = "#B87400" }
        ]);
    }

    private ForecastService Create(IForecastStrategy? strategy = null)
        => new(_factory, strategy ?? new AverageForecastStrategy());

    private void AddExpense(int year, int month, decimal amount, int categoryId = 10, int day = 10)
        => AddTransaction(TransactionType.Expense, new DateOnly(year, month, day), amount, categoryId);

    private void AddTransaction(TransactionType type, DateOnly date, decimal amount, int categoryId)
        => _factory.Data.Transactions.Add(new Transaction
        {
            Id = _nextId++,
            Date = date,
            Type = type,
            Amount = amount,
            AccountId = 1,
            CategoryId = categoryId
        });

    [Fact]
    public async Task GetNextMonthExpenses_AveragesLastThreeCompletedMonths()
    {
        AddExpense(2026, 8, 3_000m);
        AddExpense(2026, 9, 6_000m);
        AddExpense(2026, 10, 9_000m);
        AddExpense(2026, 11, 100_000m);   // текущий месяц ещё не завершён: в прогноз не входит

        var forecast = await Create().GetNextMonthExpensesAsync(Today);

        var item = Assert.Single(forecast.Items);
        Assert.Equal("Питание", item.Name);
        Assert.Equal(6_000m, item.Amount);
        Assert.Equal(6_000m, forecast.Total);
        Assert.Equal(3, forecast.MonthsUsed);
        Assert.Equal(new DateOnly(2026, 12, 1), forecast.Month);
    }

    [Fact]
    public async Task GetNextMonthExpenses_ComparesWithLastCompletedMonth()
    {
        AddExpense(2026, 8, 3_000m);
        AddExpense(2026, 9, 6_000m);
        AddExpense(2026, 10, 9_000m);

        var forecast = await Create().GetNextMonthExpensesAsync(Today);

        Assert.Equal(9_000m, forecast.PreviousMonthTotal);
        Assert.Equal(-33.33m, Math.Round(forecast.ChangePercent!.Value, 2));
    }

    [Fact]
    public async Task GetNextMonthExpenses_OnlyTwoMonthsOfHistory_AveragesAvailable()
    {
        AddExpense(2026, 9, 4_000m);
        AddExpense(2026, 10, 8_000m);

        var forecast = await Create().GetNextMonthExpensesAsync(Today);

        Assert.Equal(6_000m, forecast.Items.Single().Amount);
        Assert.Equal(2, forecast.MonthsUsed);
    }

    [Fact]
    public async Task GetNextMonthExpenses_MonthWithoutExpensesInsideHistory_CountsAsZero()
    {
        AddExpense(2026, 8, 6_000m);
        AddExpense(2026, 10, 3_000m);   // в сентябре расходов нет

        var forecast = await Create().GetNextMonthExpensesAsync(Today);

        Assert.Equal(3_000m, forecast.Items.Single().Amount);   // (6000 + 0 + 3000) / 3
        Assert.Equal(3, forecast.MonthsUsed);
    }

    [Fact]
    public async Task GetNextMonthExpenses_GroupsSubcategoriesIntoTopLevelCategory()
    {
        AddExpense(2026, 10, 2_000m, categoryId: 11);   // Продукты
        AddExpense(2026, 10, 1_000m, categoryId: 10);   // Питание

        var forecast = await Create().GetNextMonthExpensesAsync(Today);

        var item = Assert.Single(forecast.Items);
        Assert.Equal("Питание", item.Name);
        Assert.Equal(3_000m, item.Amount);
    }

    [Fact]
    public async Task GetNextMonthExpenses_OrdersCategoriesByAmountDescending()
    {
        AddExpense(2026, 10, 1_000m, categoryId: 10);
        AddExpense(2026, 10, 5_000m, categoryId: 12);

        var forecast = await Create().GetNextMonthExpensesAsync(Today);

        Assert.Equal(["Транспорт", "Питание"], forecast.Items.Select(i => i.Name));
    }

    [Fact]
    public async Task GetNextMonthExpenses_IgnoresIncomeAndTransfers()
    {
        AddExpense(2026, 10, 1_000m);
        AddTransaction(TransactionType.Income, new DateOnly(2026, 10, 5), 50_000m, categoryId: 10);

        var forecast = await Create().GetNextMonthExpensesAsync(Today);

        Assert.Equal(1_000m, forecast.Total);
    }

    [Fact]
    public async Task GetNextMonthExpenses_NoCompletedMonths_ReturnsEmptyForecast()
    {
        AddExpense(2026, 11, 5_000m);   // только текущий месяц

        var forecast = await Create().GetNextMonthExpensesAsync(Today);

        Assert.Empty(forecast.Items);
        Assert.Equal(0m, forecast.Total);
        Assert.Equal(0, forecast.MonthsUsed);
        Assert.Null(forecast.ChangePercent);
        Assert.Equal(new DateOnly(2026, 12, 1), forecast.Month);
    }

    [Fact]
    public async Task GetNextMonthExpenses_PassesSeriesFromFirstMonthWithDataOldestFirst()
    {
        AddExpense(2026, 8, 6_000m);
        AddExpense(2026, 10, 3_000m);
        var strategy = new RecordingStrategy(42m);

        var forecast = await Create(strategy).GetNextMonthExpensesAsync(Today);

        Assert.Equal([6_000m, 0m, 3_000m], Assert.Single(strategy.Series));
        Assert.Equal(42m, forecast.Items.Single().Amount);   // результат берётся у подставленной стратегии
    }

    [Fact]
    public async Task GetNextMonthExpenses_HistoryIsLimitedToTwelveMonths()
    {
        AddExpense(2025, 9, 9_999m);    // 14 месяцев назад: вне окна
        AddExpense(2026, 10, 3_000m);
        var strategy = new RecordingStrategy(1m);

        await Create(strategy).GetNextMonthExpensesAsync(Today);

        Assert.Equal([3_000m], Assert.Single(strategy.Series));
    }

    [Fact]
    public async Task GetNextMonthExpenses_ZeroForecast_OmitsCategory()
    {
        AddExpense(2026, 10, 3_000m);

        var forecast = await Create(new RecordingStrategy(0m)).GetNextMonthExpensesAsync(Today);

        Assert.Empty(forecast.Items);
        Assert.Equal(0m, forecast.Total);
    }
}