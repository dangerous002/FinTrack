using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Wpf.ViewModels;

/// <summary>
/// Основа форм редактирования. Наследник объявляет поля с атрибутами проверки
/// (через SetProperty(ref поле, значение, true)) и реализует SaveAsync.
/// </summary>
public abstract class EditViewModelBase : ObservableValidator
{
    private string? _errorMessage;

    protected EditViewModelBase()
    {
        SaveCommand = new AsyncRelayCommand(SaveInternalAsync);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
    }

    /// <summary>Заголовок окна формы.</summary>
    public abstract string Title { get; }

    public IAsyncRelayCommand SaveCommand { get; }

    public IRelayCommand CancelCommand { get; }

    /// <summary>Сообщение о нарушенном бизнес-правиле (например, «Счёт архивный»). Показывается под формой.</summary>
    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    /// <summary>Форма просит закрыть окно. Параметр: true, если данные сохранены.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Сохранение: вызывается, только если все поля прошли проверку.</summary>
    protected abstract Task SaveAsync();

    private async Task SaveInternalAsync()
    {
        ErrorMessage = null;

        ValidateAllProperties();
        if (HasErrors)
            return;

        if (!await ConfirmAsync())
            return;

        try
        {
            await SaveAsync();
        }
        catch (BusinessRuleException ex)
        {
            // Нарушено правило из ТЗ: показываем текст в форме, окно не закрываем.
            ErrorMessage = ex.Message;
            return;
        }

        CloseRequested?.Invoke(this, true);
    }


    /// <summary>
    /// Подтверждение перед необратимым сохранением. По умолчанию форма не спрашивает;
    /// если вернуть false, форма остаётся открытой и ничего не сохраняется.
    /// </summary>
    protected virtual Task<bool> ConfirmAsync() => Task.FromResult(true);
}