using System.Windows.Threading;
using FinTrack.Application.Abstractions;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Wpf.Services;

/// <summary>
/// Перехватывает необработанные исключения, чтобы приложение не закрывалось аварийно (п. 4.2 ТЗ):
/// пишет их в журнал и показывает пользователю понятное сообщение.
/// Способ показа сообщения передаётся снаружи, поэтому класс можно проверять без окон.
/// </summary>
public sealed class GlobalExceptionHandler(Action<string> showError, IAppLogger? logger = null)
{
    public const string GenericMessage = "Произошла непредвиденная ошибка. Сохранённые данные не потеряны, попробуйте повторить действие.";

    /// <summary>Текст для пользователя: сообщения правил показываем как есть, технические детали скрываем.</summary>
    public static string GetUserMessage(Exception exception) => exception switch
    {
        BusinessRuleException or NotFoundException or DatabaseUnavailableException => exception.Message,
        AggregateException aggregate => GetUserMessage(aggregate.GetBaseException()),
        _ => GenericMessage
    };

    /// <summary>Записывает исключение в журнал и показывает сообщение. <paramref name="source"/> попадает в журнал.</summary>
    public void Report(Exception exception, string source)
    {
        // Сначала журнал: если показ сообщения сам упадёт, причина уже сохранена.
        logger?.Error($"Необработанное исключение ({source})", exception);
        showError(GetUserMessage(exception));
    }

    public void Attach(Dispatcher dispatcher)
    {
        // Ошибки в потоке интерфейса: гасим падение и показываем сообщение.
        dispatcher.UnhandledException += (_, e) =>
        {
            e.Handled = true;
            Report(e.Exception, "поток интерфейса");
        };

        // Забытые фоновые задачи: помечаем ошибку обработанной и показываем сообщение в потоке интерфейса.
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            e.SetObserved();
            dispatcher.InvokeAsync(() => Report(e.Exception, "фоновая задача"));
        };

        // Последний рубеж: ошибка в чужом потоке. Процесс всё равно завершится, но причина останется в журнале.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
                Report(exception, "процесс");
        };
    }
}