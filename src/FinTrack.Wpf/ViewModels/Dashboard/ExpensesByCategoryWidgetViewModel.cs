using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Wpf.Charts;
using FinTrack.Wpf.Formatting;
using LiveChartsCore;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Расходы по категориям»: кольцевая диаграмма, итог и изменение к прошлому периоду.</summary>
public sealed class ExpensesByCategoryWidgetViewModel : ViewModelBase
{
    private const int LegendSize = 6;

    private readonly IAnalyticsService _analytics;
    private readonly PeriodSelectorViewModel _period;

    // Номер последней начатой загрузки: ответ более старого запроса не должен затирать свежий.
    private int _loadVersion;

    private ISeries[] _series = [];
    private IReadOnlyList<CategoryExpenseDto> _legend = [];
    private decimal _total;
    private decimal? _changePercent;
    private string _trendText = string.Empty;

    public ExpensesByCategoryWidgetViewModel(IAnalyticsService analytics, PeriodSelectorViewModel period, IMessenger messenger)
    {
        _analytics = analytics;
        _period = period;

        LoadCommand = new AsyncRelayCommand(LoadAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);

        // static: лямбда не захватывает this, иначе мессенджер держал бы виджет в памяти.
        messenger.Register<ExpensesByCategoryWidgetViewModel, PeriodChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));
        messenger.Register<ExpensesByCategoryWidgetViewModel, TransactionsChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));
        // Переименование или перекраска категории меняет подписи и цвета секторов.
        messenger.Register<ExpensesByCategoryWidgetViewModel, CategoriesChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));

        LoadCommand.Execute(null);
    }

    public IAsyncRelayCommand LoadCommand { get; }

    /// <summary>Секторы кольца: по одному на категорию верхнего уровня.</summary>
    public ISeries[] Series
    {
        get => _series;
        private set => SetProperty(ref _series, value);
    }

    /// <summary>Подпись под диаграммой: самые крупные категории (до шести).</summary>
    public IReadOnlyList<CategoryExpenseDto> Legend
    {
        get => _legend;
        private set => SetProperty(ref _legend, value);
    }

    public decimal Total
    {
        get => _total;
        private set
        {
            if (SetProperty(ref _total, value))
                OnPropertyChanged(nameof(HasData));
        }
    }

    /// <summary>Есть ли расходы за период; иначе в виджете показывается «Нет данных».</summary>
    public bool HasData => Total > 0m;

    public decimal? ChangePercent
    {
        get => _changePercent;
        private set => SetProperty(ref _changePercent, value);
    }

    /// <summary>«+50,0 % к прошлому месяцу»; пусто, если сравнивать не с чем.</summary>
    public string TrendText
    {
        get => _trendText;
        private set => SetProperty(ref _trendText, value);
    }

    private async Task LoadAsync()
    {
        var version = ++_loadVersion;
        var period = _period.Current;

        var breakdown = await _analytics.GetExpensesByCategoryAsync(period);
        if (version != _loadVersion)
            return;

        Series = ChartFactory.CreateExpenseDonut(breakdown);
        Legend = breakdown.Categories.Take(LegendSize).ToList();
        Total = breakdown.Total;
        ChangePercent = breakdown.ChangePercent;
        TrendText = breakdown.ChangePercent is { } percent
            ? $"{TextFormats.Percent(percent)} {TextFormats.ComparedToPrevious(period.Kind)}"
            : string.Empty;
    }
}