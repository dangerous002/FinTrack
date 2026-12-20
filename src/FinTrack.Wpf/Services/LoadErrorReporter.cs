using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Messages;

namespace FinTrack.Wpf.Services;

/// <summary>Принимает сообщения <see cref="LoadFailed"/>: пишет в журнал и сообщает пользователю.</summary>
public sealed class LoadErrorReporter
{
    public const string LoadErrorMessage = "Не удалось загрузить данные. Подробности записаны в журнал.";

    // После сбоя базы упадут сразу все виджеты; одного окна достаточно.
    private static readonly TimeSpan Throttle = TimeSpan.FromSeconds(10);

    private readonly IAppLogger _logger;
    private readonly IDialogService _dialogs;
    private readonly Func<DateTime> _now;
    private DateTime? _lastShown;

    public LoadErrorReporter(IAppLogger logger, IDialogService dialogs, IMessenger messenger, Func<DateTime>? now = null)
    {
        _logger = logger;
        _dialogs = dialogs;
        _now = now ?? (() => DateTime.Now);

        messenger.Register<LoadErrorReporter, LoadFailed>(this, static (reporter, message) => reporter.Handle(message));
    }

    private void Handle(LoadFailed message)
    {
        // В журнал попадает каждая ошибка, даже если окно не показывается.
        _logger.Error("Не удалось загрузить данные", message.Error);

        var now = _now();
        if (_lastShown is { } last && now - last < Throttle)
            return;

        _lastShown = now;

        var text = GlobalExceptionHandler.GetUserMessage(message.Error);
        _dialogs.ShowError(text == GlobalExceptionHandler.GenericMessage ? LoadErrorMessage : text);
    }
}