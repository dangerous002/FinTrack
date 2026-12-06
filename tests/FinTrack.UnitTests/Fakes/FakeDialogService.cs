using FinTrack.Wpf.Services;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.Fakes;

/// <summary>Имитация диалогов: запоминает вызовы, ответы задаются в тесте.</summary>
public sealed class FakeDialogService : IDialogService
{
    /// <summary>Что вернёт ShowDialogAsync: true, если «пользователь сохранил».</summary>
    public bool DialogResult { get; set; } = true;

    /// <summary>Что вернёт ConfirmAsync.</summary>
    public bool ConfirmResult { get; set; } = true;

    public List<Type> ShownDialogs { get; } = [];

    public List<string> ConfirmMessages { get; } = [];

    public List<string> Errors { get; } = [];

    public Task<bool> ShowDialogAsync<TViewModel>(Action<TViewModel>? configure = null)
        where TViewModel : EditViewModelBase
    {
        // ViewModel мы не создаём, поэтому configure здесь не вызывается.
        ShownDialogs.Add(typeof(TViewModel));
        return Task.FromResult(DialogResult);
    }

    public Task<bool> ConfirmAsync(string title, string message)
    {
        ConfirmMessages.Add(message);
        return Task.FromResult(ConfirmResult);
    }

    public void ShowError(string message) => Errors.Add(message);
}