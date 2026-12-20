using System.Windows.Threading;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Wpf.Services;

/// <summary>
/// Перехватывает необработанные исключения, чтобы приложение не закрывалось аварийно (п. 4.2 ТЗ).
/// Способ показа сообщения передаётся снаружи, поэтому класс можно проверять без окон.
/// </summary>
public sealed class GlobalExceptionHandler(Action<string> showError)
{
    public const string GenericMessage = "Произошла непредвиденная ошибка. Сохранённые данные не потеряны, попробуйте повторить действие.";

    /// <summary>Текст для пользователя: сообщения правил показываем как есть, технические детали скрываем.</summary>
    public static string GetUserMessage(Exception exception) => exception switch
    {
        BusinessRuleException or NotFoundException => exception.Message,
        AggregateException aggregate => GetUserMessage(aggregate.GetBaseException()),
        BusinessRuleException or NotFoundException or DatabaseUnavailableException => exception.Message,
        _ => GenericMessage
    };

    public void Attach(Dispatcher dispatcher)
    {
        // Ошибки в потоке интерфейса: гасим падение и показываем сообщение.
        dispatcher.UnhandledException += (_, e) =>
        {
            e.Handled = true;
            showError(GetUserMessage(e.Exception));
        };

        // Забытые фоновые задачи: помечаем ошибку обработанной и показываем сообщение в потоке интерфейса.
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            e.SetObserved();
            dispatcher.InvokeAsync(() => showError(GetUserMessage(e.Exception)));
        };

        // Последний рубеж: ошибка в чужом потоке. Процесс всё равно завершится, но пользователь увидит причину.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
                showError(GetUserMessage(exception));
        };
    }
}