using System.Windows;
using FinTrack.Application;
using FinTrack.Infrastructure;
using FinTrack.Infrastructure.Seed;
using Microsoft.Extensions.DependencyInjection;

namespace FinTrack.Wpf;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure();
            _services = services.BuildServiceProvider();

            await _services.GetRequiredService<DbInitializer>().InitializeAsync();

            new MainWindow().Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Не удалось запустить приложение: {ex.Message}",
                "FinTrack",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}