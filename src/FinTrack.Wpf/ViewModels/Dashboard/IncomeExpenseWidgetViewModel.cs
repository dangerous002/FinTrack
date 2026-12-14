using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Wpf.Charts;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Доходы и расходы»: столбцы по месяцам и линия тренда доходов.</summary>
public sealed class IncomeExpenseWidgetViewModel : ViewModelBase
{
    private readonly IAnalyticsService _analytics;
    private readonly PeriodSelectorViewModel _period;

    // Номер последней начатой загрузки: ответ более старого запроса не должен затирать свежий.
    private int _loadVersion;

    private ISeries[] _series = [];
    private Axis[] _xAxes = [];
    private Axis[] _yAxes = [];
    private bool _hasData;

    public IncomeExpenseWidgetViewModel(IAnalyticsService analytics, PeriodSelectorViewModel period, IMessenger messenger)
    {
        _analytics = analytics;
        _period = period;

        LoadCommand = new AsyncRelayCommand(LoadAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);

        // static: лямбда не захватывает this, иначе мессенджер держал бы виджет в памяти.
        messenger.Register<IncomeExpenseWidgetViewModel, PeriodChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));
        messenger.Register<IncomeExpenseWidgetViewModel, TransactionsChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));

        LoadCommand.Execute(null);
    }

    public IAsyncRelayCommand LoadCommand { get; }

    // CartesianChart привязывается к серии и осям по отдельности, поэтому модель разложена на три свойства.
    public ISeries[] Series
    {
        get => _series;
        private set => SetProperty(ref _series, value);
    }

    public Axis[] XAxes
    {
        get => _xAxes;
        private set => SetProperty(ref _xAxes, value);
    }

    public Axis[] YAxes
    {
        get => _yAxes;
        private set => SetProperty(ref _yAxes, value);
    }

    /// <summary>Есть ли в окне месяцев хотя бы одна операция; иначе показывается «Нет данных».</summary>
    public bool HasData
    {
        get => _hasData;
        private set => SetProperty(ref _hasData, value);
    }

    private async Task LoadAsync()
    {
        var version = ++_loadVersion;

        var totals = await _analytics.GetMonthlyTotalsAsync(_period.Current);
        if (version != _loadVersion)
            return;

        var model = ChartFactory.CreateIncomeExpenseBars(totals);
        Series = model.Series;
        XAxes = model.XAxes;
        YAxes = model.YAxes;
        HasData = totals.Any(t => t.Income > 0m || t.Expense > 0m);
    }
}