namespace FinTrack.Application.Messages;

/// <summary>Изменились счета: создан, изменён, архивирован.</summary>
public sealed record AccountsChanged;

/// <summary>Изменились категории.</summary>
public sealed record CategoriesChanged;

/// <summary>Изменились операции: добавлены, исправлены, удалены.</summary>
public sealed record TransactionsChanged;