using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Application;

public class AnalyticsServiceTests
{
    private static readonly Period November = Period.Containing(PeriodKind.Month, new DateOnly(2026, 11, 1));

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly AnalyticsService _service;
    private int _nextId = 1;

    public AnalyticsServiceTests()
    {
        _service = new AnalyticsService(_factory);

        _factory.Data.Accounts.Add(new Account { Id = 1, Name = "Карта", Type = AccountType.Debit });
        _factory.Data.Accounts.Add(new Account { Id = 2, Name = "Накопительный", Type = AccountType.Savings });

        AddCategory(10, "Питание", CategoryKind.Expense, "#2F5FD0");
        AddCategory(11, "Продукты", CategoryKind.Expense, "#2F5FD0", parentId: 10);
        AddCategory(12, "Транспорт", CategoryKind.Expense, "#B87400");
        AddCategory(20, "Зарплата", CategoryKind.Income, "#3F9B4F");
    }

    // ---------- Расходы по категориям ----------

    [Fact]
    public async Task GetExpensesByCategory_SumsOnlyExpensesOfPeriod()
    {
        AddExpense(10, 100m, new DateOnly(2026, 11, 5));
        AddExpense(10, 200m, new DateOnly(2026, 11, 20));
        AddExpense(12, 100m, new DateOnly(2026, 11, 3));
        AddExpense(10, 999m, new DateOnly(2026, 10, 31)); // другой период
        AddIncome(20, 5000m, new DateOnly(2026, 11, 10)); // не расход
        AddTransfer(300m, new DateOnly(2026, 11, 11));    // не расход

        var result = await _service.GetExpensesByCategoryAsync(November);

        Assert.Equal(400m, result.Total);
        Assert.Equal(["Питание", "Транспорт"], result.Categories.Select(c => c.Name));
        Assert.Equal([300m, 100m], result.Categories.Select(c => c.Amount));
    }

    [Fact]
    public async Task GetExpensesByCategory_CalculatesShareOfTotal()
    {
        AddExpense(10, 300m, new DateOnly(2026, 11, 5));
        AddExpense(12, 100m, new DateOnly(2026, 11, 6));

        var result = await _service.GetExpensesByCategoryAsync(November);

        Assert.Equal([75m, 25m], result.Categories.Select(c => c.SharePercent));
    }

    [Fact]
    public async Task GetExpensesByCategory_RollsSubcategoriesUpIntoParent()
    {
        AddExpense(11, 100m, new DateOnly(2026, 11, 5)); // «Продукты»
        AddExpense(10, 50m, new DateOnly(2026, 11, 6));  // «Питание»

        var result = await _service.GetExpensesByCategoryAsync(November);

        var item = Assert.Single(result.Categories);
        Assert.Equal(10, item.CategoryId);
        Assert.Equal("Питание", item.Name);
        Assert.Equal("#2F5FD0", item.Color);
        Assert.Equal(150m, item.Amount);
    }

    [Fact]
    public async Task GetExpensesByCategory_IncludesFirstAndLastDayOfPeriod()
    {
        AddExpense(10, 10m, new DateOnly(2026, 11, 1));
        AddExpense(10, 20m, new DateOnly(2026, 11, 30));
        AddExpense(10, 1000m, new DateOnly(2026, 12, 1));

        var result = await _service.GetExpensesByCategoryAsync(November);

        Assert.Equal(30m, result.Total);
    }

    [Fact]
    public async Task GetExpensesByCategory_ComparesWithPreviousPeriod()
    {
        AddExpense(10, 200m, new DateOnly(2026, 10, 15));
        AddExpense(10, 300m, new DateOnly(2026, 11, 15));

        var result = await _service.GetExpensesByCategoryAsync(November);

        Assert.Equal(50m, result.ChangePercent);
    }

    [Fact]
    public async Task GetExpensesByCategory_NoExpensesInPreviousPeriod_HasNoChangePercent()
    {
        AddExpense(10, 300m, new DateOnly(2026, 11, 15));

        var result = await _service.GetExpensesByCategoryAsync(November);

        Assert.Null(result.ChangePercent);
    }

    [Fact]
    public async Task GetExpensesByCategory_EmptyPeriod_ReturnsZeroTotalAndNoCategories()
    {
        var result = await _service.GetExpensesByCategoryAsync(November);

        Assert.Equal(0m, result.Total);
        Assert.Empty(result.Categories);
    }

    // ---------- Доходы и расходы по месяцам ----------

    [Fact]
    public async Task GetMonthlyTotals_ForMonth_ReturnsSixMonthsEndingWithIt()
    {
        var result = await _service.GetMonthlyTotalsAsync(November);

        Assert.Equal(6, result.Count);
        Assert.Equal(new DateOnly(2026, 6, 1), result[0].Month);
        Assert.Equal(new DateOnly(2026, 11, 1), result[^1].Month);
    }

    [Fact]
    public async Task GetMonthlyTotals_ForQuarter_ReturnsSixMonthsEndingWithQuarterEnd()
    {
        var fourthQuarter = Period.Containing(PeriodKind.Quarter, new DateOnly(2026, 11, 20));

        var result = await _service.GetMonthlyTotalsAsync(fourthQuarter);

        Assert.Equal(6, result.Count);
        Assert.Equal(new DateOnly(2026, 7, 1), result[0].Month);
        Assert.Equal(new DateOnly(2026, 12, 1), result[^1].Month);
    }

    [Fact]
    public async Task GetMonthlyTotals_ForYear_ReturnsTwelveMonthsOfThatYear()
    {
        var year = Period.Containing(PeriodKind.Year, new DateOnly(2026, 11, 20));

        var result = await _service.GetMonthlyTotalsAsync(year);

        Assert.Equal(12, result.Count);
        Assert.Equal(new DateOnly(2026, 1, 1), result[0].Month);
        Assert.Equal(new DateOnly(2026, 12, 1), result[^1].Month);
    }

    [Fact]
    public async Task GetMonthlyTotals_SumsIncomeAndExpensePerMonth()
    {
        AddIncome(20, 1000m, new DateOnly(2026, 11, 5));
        AddIncome(20, 500m, new DateOnly(2026, 11, 25));
        AddExpense(10, 200m, new DateOnly(2026, 11, 7));
        AddExpense(10, 50m, new DateOnly(2026, 10, 7));
        AddTransfer(300m, new DateOnly(2026, 11, 8)); // переводы не считаются

        var result = await _service.GetMonthlyTotalsAsync(November);

        var november = result.Single(m => m.Month == new DateOnly(2026, 11, 1));
        var october = result.Single(m => m.Month == new DateOnly(2026, 10, 1));
        Assert.Equal(1500m, november.Income);
        Assert.Equal(200m, november.Expense);
        Assert.Equal(50m, october.Expense);
    }

    [Fact]
    public async Task GetMonthlyTotals_MonthWithoutTransactions_HasZeros()
    {
        AddExpense(10, 200m, new DateOnly(2026, 11, 7));

        var result = await _service.GetMonthlyTotalsAsync(November);

        var august = result.Single(m => m.Month == new DateOnly(2026, 8, 1));
        Assert.Equal(0m, august.Income);
        Assert.Equal(0m, august.Expense);
    }

    // ---------- Вспомогательное ----------

    private void AddExpense(int categoryId, decimal amount, DateOnly date)
        => AddTransaction(TransactionType.Expense, amount, date, categoryId: categoryId);

    private void AddIncome(int categoryId, decimal amount, DateOnly date)
        => AddTransaction(TransactionType.Income, amount, date, categoryId: categoryId);

    private void AddTransfer(decimal amount, DateOnly date)
        => AddTransaction(TransactionType.Transfer, amount, date, targetAccountId: 2);

    private void AddTransaction(
        TransactionType type,
        decimal amount,
        DateOnly date,
        int? categoryId = null,
        int? targetAccountId = null)
    {
        _factory.Data.Transactions.Add(new Transaction
        {
            Id = _nextId++,
            Date = date,
            Type = type,
            Amount = amount,
            AccountId = 1,
            TargetAccountId = targetAccountId,
            CategoryId = categoryId
        });
    }

    private void AddCategory(int id, string name, CategoryKind kind, string color, int? parentId = null)
    {
        _factory.Data.Categories.Add(new Category
        {
            Id = id,
            Name = name,
            Kind = kind,
            Color = color,
            ParentId = parentId
        });
    }
}