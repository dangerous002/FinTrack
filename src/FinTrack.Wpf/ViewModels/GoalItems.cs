using FinTrack.Application.Dto;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Цель на экране: готовые тексты, число для полосы прогресса и признаки статуса.</summary>
public sealed class GoalItem
{
    private readonly DateOnly _today;

    public GoalItem(GoalProgressDto goal, DateOnly today)
    {
        Goal = goal;
        _today = today;
    }

    public GoalProgressDto Goal { get; }

    public string Name => Goal.Name;

    public bool IsInProgress => Goal.Status == GoalStatus.InProgress;

    public bool IsAchieved => Goal.Status == GoalStatus.Achieved;

    public bool IsOverdue => Goal.Status == GoalStatus.Overdue;

    /// <summary>«Счёт «Накопительный»» или «Портфель «Акции»».</summary>
    public string SourceText => $"{(Goal.AccountId is not null ? "Счёт" : "Портфель")} «{Goal.SourceName}»";

    public string DeadlineText => $"до {TextFormats.ShortDate(Goal.Deadline, _today)}";

    /// <summary>Для достигнутой цели пусто: срок уже не важен.</summary>
    public string DaysLeftText
    {
        get
        {
            var days = Goal.Deadline.DayNumber - _today.DayNumber;
            return Goal.Status switch
            {
                GoalStatus.Achieved => string.Empty,
                GoalStatus.Overdue => $"Просрочено на {-days} дн.",
                _ => days == 0 ? "Срок сегодня" : $"Осталось {days} дн."
            };
        }
    }

    public string StatusText => Goal.Status switch
    {
        GoalStatus.Achieved => "Достигнута",
        GoalStatus.Overdue => "Срок прошёл",
        _ => string.Empty
    };

    /// <summary>Для полосы прогресса (0–100).</summary>
    public double Percent => (double)Goal.Percent;

    // Пока не 100 % — округляем вниз, чтобы «100 %» значило «достигнута».
    public string PercentText => $"{(int)Math.Floor(Goal.Percent)}\u00A0%";

    public string CurrentText => MoneyConverter.FormatMoney(Goal.Current);

    public string TargetText => MoneyConverter.FormatMoney(Goal.TargetAmount);

    /// <summary>Главная подсказка карточки: сколько откладывать в месяц.</summary>
    public string ContributionText => Goal.Status switch
    {
        GoalStatus.Achieved => "Цель достигнута",
        GoalStatus.Overdue => $"Осталось накопить {MoneyConverter.FormatMoney(Goal.Remaining)}",
        _ => $"Откладывать {MoneyConverter.FormatMoney(Goal.MonthlyContribution ?? 0m)} в месяц"
    };
}