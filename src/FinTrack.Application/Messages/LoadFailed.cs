namespace FinTrack.Application.Messages;

/// <summary>Не удалось загрузить данные экрана или виджета; данные на экране остались прежними.</summary>
public sealed record LoadFailed(Exception Error);