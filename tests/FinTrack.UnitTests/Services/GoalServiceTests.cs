using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Services;

// Правило 10: прогресс цели = остаток счёта (стоимость портфеля) / целевая сумма.
public class GoalServiceTests
{
    private sealed class MessageLog
    {
        public int Goals { get; set; }
    }

    private static readonly DateOnly Today = new(2026, 11, 20);
    private static readonly DateOnly InTwoMonths = Today.AddDays(60);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly MessageLog _log = new();
    private readonly GoalService _service;

    public GoalServiceTests()
    {
        _factory.Data.Accounts.AddRange(
        [
            new Account { Id = 1, Name = "Карта", Type = AccountType.Debit, InitialBalance = 100_000m },
            new Account { Id = 2, Name = "Накопительный", Type = AccountType.Savings, InitialBalance = 10_000m },
            new Account { Id = 3, Name = "Вклад", Type = AccountType.Deposit, InitialBalance = 0m },
            new Account { Id = 4, Name = "Старый", Type = AccountType.Savings, IsArchived = true }
        ]);
        _factory.Data.Portfolios.AddRange(
        [
            new Portfolio { Id = 1, Name = "Акции" },
            new Portfolio { Id = 2, Name = "Архив", IsArchived = true }
        ]);

        _messenger.Register<MessageLog, GoalsChanged>(_log, static (r, _) => r.Goals++);

        _service = new GoalService(_factory, _messenger);
    }

    private void AddGoal(int id, string name, decimal target, DateOnly deadline, int? accountId = null, int? portfolioId = null)
        => _factory.Data.Goals.Add(new Goal
        {
            Id = id,
            Name = name,
            TargetAmount = target,
            Deadline = deadline,
            AccountId = accountId,
            PortfolioId = portfolioId
        });

    private static CreateGoalRequest AccountGoal(
        string name = "Отпуск",
        decimal target = 50_000m,
        int accountId = 2)
        => new(name, target, InTwoMonths, accountId, null);

    // ---------- Создание ----------

    [Fact]
    public async Task CreateAsync_AccountGoal_SavesGoalAndSendsMessage()
    {
        var id = await _service.CreateAsync(AccountGoal());

        var saved = Assert.Single(_factory.Data.Goals);
        Assert.Equal(id, saved.Id);
        Assert.Equal("Отпуск", saved.Name);
        Assert.Equal(50_000m, saved.TargetAmount);
        Assert.Equal(InTwoMonths, saved.Deadline);
        Assert.Equal(2, saved.AccountId);
        Assert.Null(saved.PortfolioId);
        Assert.Equal(1, _log.Goals);
    }

    [Fact]
    public async Task CreateAsync_PortfolioGoal_SavesGoal()
    {
        await _service.CreateAsync(new CreateGoalRequest("Пенсия", 1_000_000m, InTwoMonths, null, 1));

        var saved = Assert.Single(_factory.Data.Goals);
        Assert.Equal(1, saved.PortfolioId);
        Assert.Null(saved.AccountId);
    }

    [Fact]
    public async Task CreateAsync_TrimsName()
    {
        await _service.CreateAsync(AccountGoal(name: "  Отпуск "));

        Assert.Equal("Отпуск", _factory.Data.Goals.Single().Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task CreateAsync_EmptyName_Throws(string name)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(AccountGoal(name: name)));

        Assert.Empty(_factory.Data.Goals);
        Assert.Equal(0, _log.Goals);
    }

    [Fact]
    public async Task CreateAsync_NameLongerThan100_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(AccountGoal(name: new string('я', 101))));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task CreateAsync_NonPositiveTarget_Throws(int target)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(AccountGoal(target: target)));

        Assert.Empty(_factory.Data.Goals);
    }

    [Fact]
    public async Task CreateAsync_NoBinding_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(new CreateGoalRequest("Цель", 1_000m, InTwoMonths, null, null)));
    }

    [Fact]
    public async Task CreateAsync_BothBindings_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(new CreateGoalRequest("Цель", 1_000m, InTwoMonths, 2, 1)));
    }

    [Fact]
    public async Task CreateAsync_DebitAccount_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(AccountGoal(accountId: 1)));
    }

    [Fact]
    public async Task CreateAsync_DepositAccount_IsAllowed()
    {
        await _service.CreateAsync(AccountGoal(accountId: 3));

        Assert.Equal(3, _factory.Data.Goals.Single().AccountId);
    }

    [Fact]
    public async Task CreateAsync_ArchivedAccount_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(AccountGoal(accountId: 4)));
    }

    [Fact]
    public async Task CreateAsync_UnknownAccount_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(AccountGoal(accountId: 999)));
    }

    [Fact]
    public async Task CreateAsync_ArchivedPortfolio_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateAsync(new CreateGoalRequest("Цель", 1_000m, InTwoMonths, null, 2)));
    }

    [Fact]
    public async Task CreateAsync_UnknownPortfolio_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.CreateAsync(new CreateGoalRequest("Цель", 1_000m, InTwoMonths, null, 999)));
    }

    [Fact]
    public async Task CreateAsync_SaveFails_SendsNoMessage()
    {
        _factory.FailOnSave = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CreateAsync(AccountGoal()));

        Assert.Equal(0, _log.Goals);
    }

    // ---------- Изменение и удаление ----------

    [Fact]
    public async Task UpdateAsync_ChangesNameTargetAndDeadline_KeepsBinding()
    {
        AddGoal(1, "Отпуск", 50_000m, InTwoMonths, accountId: 2);
        var newDeadline = Today.AddDays(200);

        await _service.UpdateAsync(new UpdateGoalRequest(1, " Поездка ", 80_000m, newDeadline));

        var goal = _factory.Data.Goals.Single();
        Assert.Equal("Поездка", goal.Name);
        Assert.Equal(80_000m, goal.TargetAmount);
        Assert.Equal(newDeadline, goal.Deadline);
        Assert.Equal(2, goal.AccountId);
        Assert.Equal(1, _log.Goals);
    }

    [Fact]
    public async Task UpdateAsync_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.UpdateAsync(new UpdateGoalRequest(999, "X", 1_000m, InTwoMonths)));
    }

    [Fact]
    public async Task UpdateAsync_InvalidTarget_ThrowsAndChangesNothing()
    {
        AddGoal(1, "Отпуск", 50_000m, InTwoMonths, accountId: 2);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.UpdateAsync(new UpdateGoalRequest(1, "Отпуск", 0m, InTwoMonths)));

        Assert.Equal(50_000m, _factory.Data.Goals.Single().TargetAmount);
        Assert.Equal(0, _log.Goals);
    }

    [Fact]
    public async Task DeleteAsync_RemovesGoalAndSendsMessage()
    {
        AddGoal(1, "Отпуск", 50_000m, InTwoMonths, accountId: 2);

        await _service.DeleteAsync(1);

        Assert.Empty(_factory.Data.Goals);
        Assert.Equal(1, _log.Goals);
    }

    [Fact]
    public async Task DeleteAsync_Unknown_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(999));
    }

    // ---------- Прогресс (правило 10) ----------

    [Fact]
    public async Task GetProgressAsync_NoGoals_ReturnsEmptyList()
    {
        var result = await _service.GetProgressAsync(Today);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetProgressAsync_AccountGoal_UsesBalanceAsOfToday()
    {
        AddGoal(1, "Отпуск", 40_000m, InTwoMonths, accountId: 2);
        AddTransfer(1, new DateOnly(2026, 11, 10), 5_000m);   // уже было: остаток 15 000
        AddTransfer(2, new DateOnly(2026, 12, 1), 1_000m);    // ещё не наступило

        var goal = Assert.Single(await _service.GetProgressAsync(Today));

        Assert.Equal("Накопительный", goal.SourceName);
        Assert.Equal(15_000m, goal.Current);
        Assert.Equal(37.5m, goal.Percent);
        Assert.Equal(25_000m, goal.Remaining);
        Assert.Equal(GoalStatus.InProgress, goal.Status);
        Assert.Equal(12_500m, goal.MonthlyContribution);   // 60 дней = 2 месяца
    }

    [Fact]
    public async Task GetProgressAsync_PortfolioGoal_UsesPortfolioValue()
    {
        AddGoal(1, "Пенсия", 5_000m, InTwoMonths, portfolioId: 1);
        _factory.Data.Positions.Add(new Position
        {
            Id = 1,
            PortfolioId = 1,
            Name = "Сбербанк",
            InstrumentType = InstrumentType.Stock,
            CurrentPrice = 125m
        });
        _factory.Data.Deals.Add(new Deal
        {
            Id = 1,
            PositionId = 1,
            AccountId = 1,
            Date = new DateOnly(2026, 11, 1),
            Type = DealType.Buy,
            Quantity = 10m,
            Price = 100m
        });

        var goal = Assert.Single(await _service.GetProgressAsync(Today));

        Assert.Equal("Акции", goal.SourceName);
        Assert.Equal(1_250m, goal.Current);
        Assert.Equal(25m, goal.Percent);
    }

    [Fact]
    public async Task GetProgressAsync_TargetReached_IsAchieved()
    {
        AddGoal(1, "Подушка", 8_000m, InTwoMonths, accountId: 2);   // на счёте 10 000

        var goal = Assert.Single(await _service.GetProgressAsync(Today));

        Assert.Equal(GoalStatus.Achieved, goal.Status);
        Assert.Equal(100m, goal.Percent);
        Assert.Equal(0m, goal.Remaining);
        Assert.Equal(0m, goal.MonthlyContribution);
    }

    [Fact]
    public async Task GetProgressAsync_DeadlinePassed_IsOverdueWithoutContribution()
    {
        AddGoal(1, "Отпуск", 50_000m, Today.AddDays(-1), accountId: 2);

        var goal = Assert.Single(await _service.GetProgressAsync(Today));

        Assert.Equal(GoalStatus.Overdue, goal.Status);
        Assert.Null(goal.MonthlyContribution);
    }

    [Fact]
    public async Task GetProgressAsync_OrdersByDeadlineThenName()
    {
        AddGoal(1, "Б", 1_000m, Today.AddDays(30), accountId: 2);
        AddGoal(2, "А", 1_000m, Today.AddDays(30), accountId: 2);
        AddGoal(3, "В", 1_000m, Today.AddDays(10), accountId: 2);

        var result = await _service.GetProgressAsync(Today);

        Assert.Equal(["В", "А", "Б"], result.Select(g => g.Name));
    }

    private void AddTransfer(int id, DateOnly date, decimal amount)
        => _factory.Data.Transactions.Add(new Transaction
        {
            Id = id,
            Date = date,
            Type = TransactionType.Transfer,
            Amount = amount,
            AccountId = 1,
            TargetAccountId = 2
        });
}