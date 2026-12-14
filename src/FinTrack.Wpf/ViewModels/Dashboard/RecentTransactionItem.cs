using FinTrack.Domain.Enums;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Строка виджета «Последние операции» с готовыми подписями.</summary>
/// <param name="Title">Категория или «Перевод».</param>
/// <param name="Subtitle">«Карта · 5 ноя» или «Карта → Накопительный · 6 ноя».</param>
/// <param name="AmountText">«+1 500,00 ₽», «−400,00 ₽»; у перевода без знака.</param>
/// <param name="Type">Для цвета суммы: доход, расход, перевод.</param>
/// <param name="CategoryColor">Цвет категории; у перевода null.</param>
public sealed record RecentTransactionItem(
    int Id,
    string Title,
    string Subtitle,
    string AmountText,
    TransactionType Type,
    string? CategoryColor);