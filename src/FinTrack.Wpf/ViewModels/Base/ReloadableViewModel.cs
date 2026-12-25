using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using System.Diagnostics;
using System.IO;

namespace FinTrack.Wpf.ViewModels;

/// <summary>
/// Основа для ViewModel, которые загружают данные и перезагружаются по сообщениям.
/// Наследник переопределяет <see cref="LoadCoreAsync"/> и подписывается через <see cref="ReloadOn{TMessage}"/>.
/// </summary>
public abstract class ReloadableViewModel : ViewModelBase
{
    // Номер последней начатой загрузки: ответ более старого запроса не должен затирать свежий.
    private int _loadVersion;

    // Запоминается при первой подписке: через него сообщаем об ошибке загрузки.
    private IMessenger? _messenger;

    protected ReloadableViewModel()
    {
        // Параллельные запуски разрешены: иначе перезагрузка по новому сообщению пропадала бы,
        // пока идёт предыдущая; устаревшие ответы отсекает номер загрузки.
        LoadCommand = new AsyncRelayCommand(ReloadAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);
    }

    public IAsyncRelayCommand LoadCommand { get; }

    /// <summary>
    /// Фаза 1: получить данные. Возвращает действие, которое запишет их в свойства;
    /// оно выполнится, только если за это время не началась более новая загрузка.
    /// По умолчанию загружать нечего (страницы-заглушки).
    /// </summary>
    protected virtual Task<Action> LoadCoreAsync() => Task.FromResult<Action>(static () => { });

    /// <summary>Перезагружать при каждом сообщении указанного типа.</summary>
    protected void ReloadOn<TMessage>(IMessenger messenger) where TMessage : class
    {
        _messenger = messenger;

        // static: лямбда не захватывает this, иначе мессенджер держал бы ViewModel в памяти.
        messenger.Register<ReloadableViewModel, TMessage>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));
    }

    private async Task ReloadAsync()
    {
        var version = ++_loadVersion;
        var stopwatch = Stopwatch.StartNew();

        Action apply;
        try
        {
            apply = await LoadCoreAsync();
        }
        catch (Exception ex) when (_messenger is { } messenger)
        {
            // Данные на экране остаются прежними; об ошибке позаботится LoadErrorReporter.
            messenger.Send(new LoadFailed(ex));
            return;
        }

        if (version == _loadVersion)
        {
            apply();

            // Время до готовых данных на экране; устаревшие загрузки не измеряем.
            _messenger?.Send(new LoadMeasured(GetType().Name, stopwatch.Elapsed));
        }
    }
}