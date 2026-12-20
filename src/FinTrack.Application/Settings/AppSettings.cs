using FinTrack.Domain.Enums;

namespace FinTrack.Application.Settings;

/// <summary>Настройки приложения. Неизменяемая запись: меняем копией через <c>with</c>.</summary>
public sealed record AppSettings(
    PeriodKind DefaultPeriodKind = PeriodKind.Month,
    AppTheme Theme = AppTheme.Light);