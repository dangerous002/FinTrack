using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Demo;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Кнопка «Заполнить демо-данными» в боковой панели.</summary>
public sealed class DemoDataViewModel : ObservableObject
{
    private readonly DemoDataSeeder _seeder;
    private readonly IClock _clock;
    private string _statusText = string.Empty;

    public DemoDataViewModel(DemoDataSeeder seeder, IClock clock)
    {
        _seeder = seeder;
        _clock = clock;
        SeedCommand = new AsyncRelayCommand(SeedAsync);
    }

    public IAsyncRelayCommand SeedCommand { get; }

    /// <summary>Результат последнего запуска; пустая строка — ничего не показываем.</summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    private async Task SeedAsync()
    {
        StatusText = "Заполняю…";
        try
        {
            var created = await _seeder.SeedAsync(_clock.Today);
            StatusText = created == 0
                ? "Демо-данные не добавлены: в базе уже есть счета."
                : $"Добавлено операций: {created}.";
        }
        catch (Exception ex)
        {
            StatusText = $"Не удалось добавить демо-данные: {ex.Message}";
        }
    }
}