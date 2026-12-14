using FinTrack.Domain.ValueObjects;

namespace FinTrack.Application.Messages;

/// <summary>Пользователь выбрал другой период: виджеты и страницы должны перезагрузиться.</summary>
public sealed record PeriodChanged(Period Period);