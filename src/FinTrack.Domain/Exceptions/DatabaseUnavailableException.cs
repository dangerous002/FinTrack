namespace FinTrack.Domain.Exceptions;

/// <summary>
/// База данных недоступна: файл занят, повреждён или к нему нет доступа.
/// Сообщение уже написано для пользователя и показывается как есть.
/// </summary>
public sealed class DatabaseUnavailableException(string message, Exception inner)
    : Exception(message, inner);