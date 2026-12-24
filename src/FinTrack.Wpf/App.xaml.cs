using FinTrack.Application;
using FinTrack.Application.Abstractions;
using FinTrack.Domain.Exceptions;
using FinTrack.Infrastructure;
using FinTrack.Infrastructure.Logging;
using FinTrack.Infrastructure.Seed;
using FinTrack.Wpf.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Markup;
using FinTrack.Application.Settings;

namespace FinTrack.Wpf;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("ru-RU")));

        base.OnStartup(e);

        var logger = new FileLogger(FileLogger.DefaultDirectory);
        logger.Info("Запуск приложения");

        try
        {
            var services = new ServiceCollection();
            services.AddSingleton<IAppLogger>(logger);
            services.AddApplication();
            services.AddInfrastructure();
            services.AddPresentation();
            _services = services.BuildServiceProvider();
            // Создаём заранее: подписка на LoadFailed должна появиться до загрузки первых виджетов.
            _services.GetRequiredService<LoadErrorReporter>();

            _services.GetRequiredService<LoadTimingLogger>();


            // Сохранённая тема применяется до показа окна, чтобы оно не мигнуло светлым.
            var settings = _services.GetRequiredService<ISettingsService>();
            _services.GetRequiredService<IThemeService>().Apply(settings.Current.Theme);

            var dialogs = _services.GetRequiredService<IDialogService>();
            new GlobalExceptionHandler(dialogs.ShowError, logger).Attach(Dispatcher);

            await _services.GetRequiredService<DbInitializer>().InitializeAsync();

            var mainWindow = _services.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            logger.Error("Не удалось запустить приложение", ex);

            // Сообщение о базе уже написано для пользователя; остальное объясняем отсылкой к журналу.
            var reason = ex is DatabaseUnavailableException
                ? ex.Message
                : $"Подробности записаны в журнал: {FileLogger.DefaultDirectory}";

            MessageBox.Show(
                $"Не удалось запустить приложение. {reason}",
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