using FinTrack.Domain.Enums;

namespace FinTrack.Domain.ValueObjects;

/// <summary>Состояние цели на дату: накоплено, осталось, процент, статус и ежемесячный взнос.</summary>
/// <param name="Percent">От 0 до 100.</param>
/// <param name="MonthlyContribution">0 для достигнутой цели; <c>null</c>, если срок прошёл.</param>
public readonly record struct GoalProgress(
    decimal Current,
    decimal Target,
    decimal Remaining,
    decimal Percent,
    GoalStatus Status,
    decimal? MonthlyContribution);