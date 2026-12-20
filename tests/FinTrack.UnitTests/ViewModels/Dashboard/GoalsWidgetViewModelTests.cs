using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels.Dashboard;

namespace FinTrack.UnitTests.ViewModels.Dashboard;

public class GoalsWidgetViewModelTests
{
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly StubGoalService _goals = new();

    [Fact]
    public async Task Load_ShowsThreeClosestUnfinishedGoalsByPercent()
    {
        _goals.Items.AddRange(
        [
            Goal(1, "Отпуск", 20m, GoalStatus.InProgress),
            Goal(2, "Ноутбук", 90m, GoalStatus.InProgress),
            Goal(3, "Машина", 5m, GoalStatus.InProgress),
            Goal(4, "Подушка", 60m, GoalStatus.InProgress),
            Goal(5, "Телефон", 100m, GoalStatus.Achieved)
        ]);

        var widget = await CreateWidgetAsync();

        Assert.Equal(["Ноутбук", "Подушка", "Отпуск"], widget.Items.Select(i => i.Name));
        Assert.Equal(90d, widget.Items[0].Percent);
        Assert.Equal("Достигнуто 1 из 5", widget.SummaryText);
        Assert.True(widget.HasData);
    }

    [Fact]
    public async Task Load_OverdueGoal_ShowsHint()
    {
        _goals.Items.Add(Goal(1, "Отпуск", 40m, GoalStatus.Overdue));

        var widget = await CreateWidgetAsync();

        Assert.Equal("Срок прошёл", Assert.Single(widget.Items).Hint);
    }

    [Fact]
    public async Task Load_NoGoals_HasNoData()
    {
        var widget = await CreateWidgetAsync();

        Assert.False(widget.HasData);
        Assert.Empty(widget.Items);
    }

    [Fact]
    public async Task GoalsChanged_Reloads()
    {
        var widget = await CreateWidgetAsync();

        _goals.Items.Add(Goal(1, "Отпуск", 40m, GoalStatus.InProgress));
        _messenger.Send(new GoalsChanged());
        await Settle(widget);

        Assert.Single(widget.Items);
    }

    private async Task<GoalsWidgetViewModel> CreateWidgetAsync()
    {
        var widget = new GoalsWidgetViewModel(_goals, new FixedClock(), _messenger);
        await Settle(widget);
        return widget;
    }

    private static Task Settle(GoalsWidgetViewModel widget)
        => widget.LoadCommand.ExecutionTask ?? Task.CompletedTask;

    private static GoalProgressDto Goal(int id, string name, decimal percent, GoalStatus status)
        => new(id, name, 1000m, new DateOnly(2027, 5, 20), 1, null, "Карта",
            percent * 10m, 1000m - percent * 10m, percent, status, null);

    private sealed class StubGoalService : IGoalService
    {
        public List<GoalProgressDto> Items { get; } = [];

        public Task<IReadOnlyList<GoalProgressDto>> GetProgressAsync(DateOnly today, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<GoalProgressDto>>(Items.ToList());

        public Task<int> CreateAsync(CreateGoalRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task UpdateAsync(UpdateGoalRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeleteAsync(int id, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}