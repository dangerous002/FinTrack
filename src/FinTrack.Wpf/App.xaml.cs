using FinTrack.Application;
using FinTrack.Infrastructure;
using FinTrack.Infrastructure.Seed;
using FinTrack.Wpf.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace FinTrack.Wpf;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var exceptionHandler = new GlobalExceptionHandler(message => MessageBox.Show(message, "FinTrack", MessageBoxButton.OK, MessageBoxImage.Error));
        exceptionHandler.Attach(Dispatcher);

        try
        {
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure();
            services.AddPresentation();
            _services = services.BuildServiceProvider();

            await _services.GetRequiredService<DbInitializer>().InitializeAsync();

            var mainWindow = _services.GetRequiredService<MainWindow>();
            mainWindow.Show();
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