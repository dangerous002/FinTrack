namespace FinTrack.Application.Messages;

// Сообщения-сигналы, данных внутри нет, подписчик сам перезагружает нужное из сервиса.
// Отправляются сервисом после успешного сохранения (через IMessenger.Send).

/// <summary>Изменились счета: создан, изменён, архивирован.</summary>
public sealed record AccountsChanged;

/// <summary>Изменились категории.</summary>
public sealed record CategoriesChanged;

/// <summary>Изменились операции: добавлены, исправлены, удалены.</summary>
public sealed record TransactionsChanged;