using FinTrack.Domain.Enums;

namespace FinTrack.Application.Dto;

/// <summary>Привязка ровно одна: <paramref name="AccountId"/> или <paramref name="PortfolioId"/>.</summary>
public sealed record CreateGoalRequest(
    string Name,
    decimal TargetAmount,
    DateOnly Deadline,
    int? AccountId,
    int? PortfolioId);

/// <summary>Привязка после создания не меняется: другой источник — это другая цель.</summary>
public sealed record UpdateGoalRequest(
    int Id, 
    string Name, 
    decimal TargetAmount, 
    DateOnly Deadline);

/// <summary>Цель с расчётом прогресса на дату (правило 10).</summary>
/// <param name="SourceName">Название привязанного счёта или портфеля.</param>
/// <param name="Current">Остаток счёта или стоимость портфеля.</param>
/// <param name="Percent">От 0 до 100.</param>
/// <param name="MonthlyContribution">0 для достигнутой цели; <c>null</c>, если срок прошёл.</param>
public sealed record GoalProgressDto(
    int Id,
    string Name,
    decimal TargetAmount,
    DateOnly Deadline,
    int? AccountId,
    int? PortfolioId,
    string SourceName,
    decimal Current,
    decimal Remaining,
    decimal Percent,
    GoalStatus Status,
    decimal? MonthlyContribution);