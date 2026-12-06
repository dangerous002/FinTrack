using FinTrack.Wpf.ViewModels;

namespace FinTrack.Wpf.Services;

public interface IDialogService
{
    /// <summary>
    /// Открывает форму редактирования. <paramref name="configure"/> получает ViewModel до показа
    /// (например, чтобы загрузить в неё редактируемый счёт). Возвращает true, если данные сохранены.
    /// </summary>
    Task<bool> ShowDialogAsync<TViewModel>(Action<TViewModel>? configure = null) where TViewModel : EditViewModelBase;

    /// <summary>Вопрос «Да / Нет», например перед удалением.</summary>
    Task<bool> ConfirmAsync(string title, string message);

    void ShowError(string message);
}