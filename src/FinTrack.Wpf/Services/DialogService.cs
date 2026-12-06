using System.Windows;
using FinTrack.Wpf.ViewModels;
using FinTrack.Wpf.Views;
using Microsoft.Extensions.DependencyInjection;

namespace FinTrack.Wpf.Services;

public sealed class DialogService(IServiceProvider services) : IDialogService
{
    private const string AppTitle = "FinTrack";

    public Task<bool> ShowDialogAsync<TViewModel>(Action<TViewModel>? configure = null) where TViewModel : EditViewModelBase
    {
        var viewModel = services.GetRequiredService<TViewModel>();
        configure?.Invoke(viewModel);

        var window = new DialogWindow
        {
            DataContext = viewModel,
            Owner = System.Windows.Application.Current.MainWindow
        };

        // Форма сообщила, что закрываться пора: результат окна = «сохранено или нет».
        viewModel.CloseRequested += (_, saved) => window.DialogResult = saved;

        // Окно модальное: метод вернётся, когда его закроют (в том числе крестиком, тогда результат false).
        var result = window.ShowDialog() == true;
        return Task.FromResult(result);
    }

    public Task<bool> ConfirmAsync(string title, string message)
    {
        var answer = MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        return Task.FromResult(answer == MessageBoxResult.Yes);
    }

    public void ShowError(string message)
        => MessageBox.Show(message, AppTitle, MessageBoxButton.OK, MessageBoxImage.Error);
}