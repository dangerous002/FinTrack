using System.Globalization;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Строка виджета «Цели»: название и заполненность.</summary>
public sealed record GoalWidgetItem(string Name, double Percent, string PercentText, string Hint);

/// <summary>Виджет «Цели»: три ближайшие к достижению незавершённые цели и сводка.</summary>
public sealed class GoalsWidgetViewModel : ReloadableViewModel
{
    #region Fields
    private const int ItemsCount = 3;
    private static readonly CultureInfo Russian = new("ru-RU");
    private readonly IGoalService _goals;
    private readonly IClock _clock;
    private IReadOnlyList<GoalWidgetItem> _items = [];
    private string _summaryText = string.Empty;
    private bool _hasData;
    #endregion

    #region Constructor
    public GoalsWidgetViewModel(IGoalService goals, IClock clock, IMessenger messenger)
    {
        _goals = goals;
        _clock = clock;

        // Прогресс цели зависит от остатка счёта или стоимости портфеля.
        ReloadOn<GoalsChanged>(messenger);
        ReloadOn<AccountsChanged>(messenger);
        ReloadOn<TransactionsChanged>(messenger);
        ReloadOn<InvestmentsChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Properties
    public IReadOnlyList<GoalWidgetItem> Items
    {
        get => _items;
        private set => SetProperty(ref _items, value);
    }

    /// <summary>«Достигнуто 1 из 3».</summary>
    public string SummaryText
    {
        get => _summaryText;
        private set => SetProperty(ref _summaryText, value);
    }

    /// <summary>Есть ли хоть одна цель; иначе «Целей пока нет».</summary>
    public bool HasData
    {
        get => _hasData;
        private set => SetProperty(ref _hasData, value);
    }
    #endregion

    #region Methods
    protected override async Task<Action> LoadCoreAsync()
    {
        var goals = await _goals.GetProgressAsync(_clock.Today);

        return () =>
        {
            Items = goals
                .Where(g => g.Status != GoalStatus.Achieved)
                .OrderByDescending(g => g.Percent)
                .Take(ItemsCount)
                .Select(g => new GoalWidgetItem(
                    g.Name,
                    (double)g.Percent,
                    g.Percent.ToString("0", Russian) + "\u00A0%",
                    g.Status == GoalStatus.Overdue ? "Срок прошёл" : string.Empty))
                .ToList();

            HasData = goals.Count > 0;
            SummaryText = $"Достигнуто {goals.Count(g => g.Status == GoalStatus.Achieved)} из {goals.Count}";
        };
    } 
    #endregion
}