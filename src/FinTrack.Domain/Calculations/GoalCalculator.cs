using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Domain.Calculations;

/// <summary>Расчёты по цели (правило 10). Не зависит от базы данных и текущей даты: «сегодня» передаётся явно.</summary>
public static class GoalCalculator
{
    private const double DaysInMonth = 30d;

    /// <param name="current">Остаток привязанного счёта или стоимость привязанного портфеля.</param>
    public static GoalProgress Calculate(decimal current, decimal target, DateOnly deadline, DateOnly today)
    {
        if (target <= 0m)
            throw new ArgumentOutOfRangeException(nameof(target), "Целевая сумма должна быть больше нуля.");

        var remaining = Math.Max(target - current, 0m);
        var percent = Math.Clamp(current / target * 100m, 0m, 100m);

        if (remaining == 0m)
            return new GoalProgress(current, target, remaining, percent, GoalStatus.Achieved, 0m);

        if (deadline < today)
            return new GoalProgress(current, target, remaining, percent, GoalStatus.Overdue, null);

        // Округляем вверх до копейки: платёж по этой формуле гарантированно доводит до цели.
        var monthly = Math.Ceiling(remaining / MonthsLeft(today, deadline) * 100m) / 100m;
        return new GoalProgress(current, target, remaining, percent, GoalStatus.InProgress, monthly);
    }

    /// <summary>Сколько месячных взносов осталось до срока: дни ÷ 30 с округлением вверх, но не меньше одного.</summary>
    public static int MonthsLeft(DateOnly today, DateOnly deadline)
    {
        var days = deadline.DayNumber - today.DayNumber;
        return Math.Max(1, (int)Math.Ceiling(days / DaysInMonth));
    }
}