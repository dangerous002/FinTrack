using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Wpf.Charts;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Доходы и расходы»: столбцы по месяцам и линия тренда доходов.</summary>
public sealed class IncomeExpenseWidgetViewModel : ReloadableViewModel
{
    #region Fields
    private readonly IAnalyticsService _analytics;
    private readonly PeriodSelectorViewModel _period;
    private ISeries[] _series = [];
    private Axis[] _xAxes = [];
    private Axis[] _yAxes = [];
    private bool _hasData;
    #endregion

    #region Constructor
    public IncomeExpenseWidgetViewModel(IAnalyticsService analytics, PeriodSelectorViewModel period, IMessenger messenger)
    {
        _analytics = analytics;
        _period = period;

        ReloadOn<PeriodChanged>(messenger);
        ReloadOn<TransactionsChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Properties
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
    #endregion

    #region Methods
    protected override async Task<Action> LoadCoreAsync()
    {
        var totals = await _analytics.GetMonthlyTotalsAsync(_period.Current);

        return () =>
        {
            var model = ChartFactory.CreateIncomeExpenseBars(totals);
            Series = model.Series;
            XAxes = model.XAxes;
            YAxes = model.YAxes;
            HasData = totals.Any(t => t.Income > 0m || t.Expense > 0m);
        };
    } 
    #endregion
}