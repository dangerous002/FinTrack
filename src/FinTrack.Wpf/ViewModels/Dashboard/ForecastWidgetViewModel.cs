using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.Formatting;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Прогноз расходов»: ожидаемые траты на следующий месяц и самые крупные категории.</summary>
public sealed class ForecastWidgetViewModel : ReloadableViewModel
{
    #region Fields
    private const int ItemsCount = 4;

    private static readonly string[] MonthNames =
    [
        "январь", "февраль", "март", "апрель", "май", "июнь",
        "июль", "август", "сентябрь", "октябрь", "ноябрь", "декабрь"
    ];

    private readonly IForecastService _forecast;
    private readonly IClock _clock;

    private decimal _total;
    private bool _hasData;
    private string _monthText = string.Empty;
    private string _changeText = string.Empty;
    private IReadOnlyList<ForecastItemDto> _items = [];
    #endregion

    #region Constructor
    public ForecastWidgetViewModel(IForecastService forecast, IClock clock, IMessenger messenger)
    {
        _forecast = forecast;
        _clock = clock;

        // Прогноз всегда на следующий месяц и от выбранного периода не зависит.
        ReloadOn<TransactionsChanged>(messenger);
        ReloadOn<CategoriesChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Properties
    public decimal Total
    {
        get => _total;
        private set => SetProperty(ref _total, value);
    }

    /// <summary>Есть ли из чего считать прогноз; иначе «Недостаточно данных».</summary>
    public bool HasData
    {
        get => _hasData;
        private set => SetProperty(ref _hasData, value);
    }

    /// <summary>«на декабрь 2026».</summary>
    public string MonthText
    {
        get => _monthText;
        private set => SetProperty(ref _monthText, value);
    }

    /// <summary>«+5,0 % к прошлому месяцу»; пусто, если сравнить не с чем.</summary>
    public string ChangeText
    {
        get => _changeText;
        private set => SetProperty(ref _changeText, value);
    }

    /// <summary>Самые крупные категории прогноза (до четырёх).</summary>
    public IReadOnlyList<ForecastItemDto> Items
    {
        get => _items;
        private set => SetProperty(ref _items, value);
    }
    #endregion

    #region Methods
    protected override async Task<Action> LoadCoreAsync()
    {
        var forecast = await _forecast.GetNextMonthExpensesAsync(_clock.Today);

        return () =>
        {
            Total = forecast.Total;
            Items = forecast.Items.Take(ItemsCount).ToList();
            HasData = forecast.Total > 0m;
            MonthText = MonthText = FormatMonth(forecast.Month);
            ChangeText = forecast.ChangePercent is { } percent
                ? $"{TextFormats.Percent(percent)} {TextFormats.ComparedToPrevious(PeriodKind.Month)}"
                : string.Empty;
        };
    }

    /// <summary>«на декабрь 2026».</summary>
    internal static string FormatMonth(DateOnly month)
        => $"на {MonthNames[month.Month - 1]} {month.Year}"; 
    #endregion
}