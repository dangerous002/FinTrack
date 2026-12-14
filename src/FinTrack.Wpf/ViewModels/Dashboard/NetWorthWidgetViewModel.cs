using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Wpf.Formatting;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Чистый капитал»: значение на конец периода и изменение к прошлому периоду.</summary>
public sealed class NetWorthWidgetViewModel : ViewModelBase
{
    private readonly INetWorthService _netWorth;
    private readonly PeriodSelectorViewModel _period;
    private readonly IClock _clock;

    // Номер последней начатой загрузки: ответ более старого запроса не должен затирать свежий.
    private int _loadVersion;

    private decimal _value;
    private decimal? _changePercent;
    private string _changeAmountText = string.Empty;
    private string _trendText = string.Empty;

    public NetWorthWidgetViewModel(INetWorthService netWorth, PeriodSelectorViewModel period, IClock clock, IMessenger messenger)
    {
        _netWorth = netWorth;
        _period = period;
        _clock = clock;

        LoadCommand = new AsyncRelayCommand(LoadAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);

        // static: лямбда не захватывает this, иначе мессенджер держал бы виджет в памяти.
        messenger.Register<NetWorthWidgetViewModel, PeriodChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));
        messenger.Register<NetWorthWidgetViewModel, TransactionsChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));
        messenger.Register<NetWorthWidgetViewModel, AccountsChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));

        LoadCommand.Execute(null);
    }

    public IAsyncRelayCommand LoadCommand { get; }

    /// <summary>Чистый капитал на конец выбранного периода (для текущего: на сегодня).</summary>
    public decimal Value
    {
        get => _value;
        private set => SetProperty(ref _value, value);
    }

    /// <summary>Изменение к прошлому периоду в процентах; null, если сравнивать не с чем.</summary>
    public decimal? ChangePercent
    {
        get => _changePercent;
        private set => SetProperty(ref _changePercent, value);
    }

    /// <summary>«+500,00 ₽» или «−200,00 ₽».</summary>
    public string ChangeAmountText
    {
        get => _changeAmountText;
        private set => SetProperty(ref _changeAmountText, value);
    }

    /// <summary>«+5,0 % к прошлому месяцу»; пустая строка, если процент посчитать нельзя.</summary>
    public string TrendText
    {
        get => _trendText;
        private set => SetProperty(ref _trendText, value);
    }

    private async Task LoadAsync()
    {
        var version = ++_loadVersion;
        var period = _period.Current;

        var result = await _netWorth.GetNetWorthAsync(period, _clock.Today);
        if (version != _loadVersion)
            return;

        Value = result.Value;
        ChangePercent = result.ChangePercent;
        ChangeAmountText = TextFormats.SignedMoney(result.Change);
        TrendText = result.ChangePercent is { } percent
            ? $"{TextFormats.Percent(percent)} {TextFormats.ComparedToPrevious(period.Kind)}"
            : string.Empty;
    }
}