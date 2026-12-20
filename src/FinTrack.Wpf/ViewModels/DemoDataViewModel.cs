using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Demo;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Кнопки «Заполнить демо-данными» и «Демо: 10 000 операций» в боковой панели.</summary>
public sealed class DemoDataViewModel : ObservableObject
{
    private readonly DemoDataSeeder _seeder;
    private readonly IClock _clock;
    private string _statusText = string.Empty;
    private bool _isBusy;

    public DemoDataViewModel(DemoDataSeeder seeder, IClock clock)
    {
        _seeder = seeder;
        _clock = clock;
        SeedCommand = new AsyncRelayCommand(() => RunAsync(large: false), () => !_isBusy);
        SeedLargeCommand = new AsyncRelayCommand(() => RunAsync(large: true), () => !_isBusy);
    }

    public IAsyncRelayCommand SeedCommand { get; }

    /// <summary>10 000 операций за три года: проверка скорости экранов.</summary>
    public IAsyncRelayCommand SeedLargeCommand { get; }

    /// <summary>Результат последнего запуска; пустая строка — ничего не показываем.</summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    private async Task RunAsync(bool large)
    {
        SetBusy(true);
        StatusText = "Заполняю…";
        try
        {
            var stopwatch = Stopwatch.StartNew();
            var created = large
                ? await _seeder.SeedLargeAsync(_clock.Today)
                : await _seeder.SeedAsync(_clock.Today);

            StatusText = created == 0
                ? "Демо-данные не добавлены: в базе уже есть счета."
                : large
                    ? $"Добавлено операций: {created} за {stopwatch.Elapsed.TotalSeconds:0.0} с."
                    : $"Добавлено операций: {created}.";
        }
        catch (Exception ex)
        {
            StatusText = $"Не удалось добавить демо-данные: {ex.Message}";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool value)
    {
        _isBusy = value;
        SeedCommand.NotifyCanExecuteChanged();
        SeedLargeCommand.NotifyCanExecuteChanged();
    }
}