using FinTrack.Domain.Enums;

namespace FinTrack.Application.Dto;

/// <summary>Счёт вместе с вычисленным остатком (для вывода).</summary>
public sealed record AccountBalanceDto(
    int Id,
    string Name,
    AccountType Type,
    decimal InitialBalance,
    decimal Balance,
    decimal? InterestRate,
    int? TermMonths,
    bool IsArchived);

/// <summary>Данные для создания счёта. Ставка и срок допустимы только у вклада.</summary>
public sealed record CreateAccountRequest(
    string Name,
    AccountType Type,
    decimal InitialBalance,
    decimal? InterestRate,
    int? TermMonths);

/// <summary>Данные для изменения счёта. Тип счёта после создания не меняется.</summary>
public sealed record UpdateAccountRequest(
    int Id,
    string Name,
    decimal InitialBalance,
    decimal? InterestRate,
    int? TermMonths);