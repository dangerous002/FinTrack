namespace FinTrack.Wpf.Services;

/// <summary>
/// Единые вопросы «Удалить?» и «Архивировать?»: один шаблон заголовка и текста на весь проект.
/// Слово передаётся в двух падежах: «Удаление счёта» (родительный) и «Удалить счёт» (винительный).
/// </summary>
public static class DialogServiceExtensions
{
    public const string IrreversibleNote = "Это действие нельзя отменить.";

    /// <summary>
    /// «Удалить счёт «Карта»? Это действие нельзя отменить.» Необязательное <paramref name="details"/>
    /// дописывается в конец, например что останется на месте после удаления.
    /// </summary>
    public static Task<bool> ConfirmDeleteAsync(
        this IDialogService dialogs,
        string subjectGenitive,
        string subjectAccusative,
        string name,
        string? details = null)
    {
        var message = $"Удалить {subjectAccusative} «{name}»? {IrreversibleNote}";
        if (!string.IsNullOrWhiteSpace(details))
            message += " " + details;

        return dialogs.ConfirmAsync($"Удаление {subjectGenitive}", message);
    }

    /// <summary>«Архивировать счёт «Карта»? История операций сохранится.» Пояснение обязательно: оно у каждого вида своё.</summary>
    public static Task<bool> ConfirmArchiveAsync(
        this IDialogService dialogs,
        string subjectGenitive,
        string subjectAccusative,
        string name,
        string details)
        => dialogs.ConfirmAsync(
            $"Архивация {subjectGenitive}",
            $"Архивировать {subjectAccusative} «{name}»? {details}");
}