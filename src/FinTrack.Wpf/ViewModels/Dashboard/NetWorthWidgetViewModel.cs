using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Wpf.Formatting;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Чистый капитал»: значение на конец периода и изменение к прошлому периоду.</summary>
public sealed class NetWorthWidgetViewModel : ReloadableViewModel
{
    #region Fields
    private readonly INetWorthService _netWorth;
    private readonly PeriodSelectorViewModel _period;
    private readonly IClock _clock;
    private static readonly System.Globalization.CultureInfo RussianCulture = new("ru-RU");
    private decimal _value;
    private decimal? _changePercent;
    private string _changeAmountText = string.Empty;
    private string _trendText = string.Empty;
    private string _breakdownText = string.Empty;
    #endregion

    #region Constructor
    public NetWorthWidgetViewModel(INetWorthService netWorth, PeriodSelectorViewModel period, IClock clock, IMessenger messenger)
    {
        _netWorth = netWorth;
        _period = period;
        _clock = clock;

        ReloadOn<PeriodChanged>(messenger);
        ReloadOn<TransactionsChanged>(messenger);
        ReloadOn<AccountsChanged>(messenger);

        // Сделки и цены меняют стоимость портфелей, а значит и капитал.
        ReloadOn<InvestmentsChanged>(messenger);

        // Создание, продажа и удаление имущества меняют капитал.
        ReloadOn<AssetsChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Properties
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

    /// <summary>«Счета … · Инвестиции … · Имущество …»; показываются только непустые части, счета всегда.</summary>
    public string BreakdownText
    {
        get => _breakdownText;
        private set => SetProperty(ref _breakdownText, value);
    }
    #endregion

    #region Methods
    protected override async Task<Action> LoadCoreAsync()
    {
        var period = _period.Current;
        var result = await _netWorth.GetNetWorthAsync(period, _clock.Today);

        return () =>
        {
            Value = result.Value;
            ChangePercent = result.ChangePercent;
            ChangeAmountText = TextFormats.SignedMoney(result.Change);
            TrendText = result.ChangePercent is { } percent
                ? $"{TextFormats.Percent(percent)} {TextFormats.ComparedToPrevious(period.Kind)}"
                : string.Empty;

            var parts = new List<string> { $"Счета {FormatMoney(result.AccountsValue)}" };
            if (result.PortfoliosValue != 0m)
                parts.Add($"Инвестиции {FormatMoney(result.PortfoliosValue)}");
            if (result.AssetsValue != 0m)
                parts.Add($"Имущество {FormatMoney(result.AssetsValue)}");

            BreakdownText = string.Join(" · ", parts);
        };
    }

    private static string FormatMoney(decimal value)
        => value.ToString("N2", RussianCulture) + "\u00A0₽"; 
    #endregion
}