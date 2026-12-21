using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Messages;

namespace FinTrack.Wpf.Services;

/// <summary>Пишет в журнал время загрузки экранов; превышение предела ТЗ (1 с) помечает отдельно.</summary>
public sealed class LoadTimingLogger
{
    /// <summary>Быстрее этого времени в журнал не пишем.</summary>
    public static readonly TimeSpan LogThreshold = TimeSpan.FromMilliseconds(50);

    /// <summary>Предел из ТЗ 4.2.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(1);

    private readonly IAppLogger _logger;

    public LoadTimingLogger(IAppLogger logger, IMessenger messenger)
    {
        _logger = logger;
        messenger.Register<LoadTimingLogger, LoadMeasured>(this, static (timing, message) => timing.Handle(message));
    }

    private void Handle(LoadMeasured message)
    {
        if (message.Elapsed < LogThreshold)
            return;

        var milliseconds = (int)message.Elapsed.TotalMilliseconds;
        _logger.Info(message.Elapsed > Limit
            ? $"Загрузка {message.Name}: {milliseconds} мс — ПРЕВЫШЕН предел 1 с (ТЗ 4.2)"
            : $"Загрузка {message.Name}: {milliseconds} мс");
    }
}