using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Wpf.Charts;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Динамика капитала»: линия по месяцам и линия тренда.</summary>
public sealed class NetWorthHistoryWidgetViewModel : ReloadableViewModel
{
    #region Fields
    private readonly INetWorthService _netWorth;
    private readonly PeriodSelectorViewModel _period;
    private readonly IClock _clock;
    private ISeries[] _series = [];
    private Axis[] _xAxes = [];
    private Axis[] _yAxes = [];
    private bool _hasData;
    #endregion

    #region Constructor
    public NetWorthHistoryWidgetViewModel(INetWorthService netWorth, PeriodSelectorViewModel period, IClock clock, IMessenger messenger)
    {
        _netWorth = netWorth;
        _period = period;
        _clock = clock;

        ReloadOn<PeriodChanged>(messenger);
        ReloadOn<TransactionsChanged>(messenger);
        ReloadOn<AccountsChanged>(messenger);
        ReloadOn<InvestmentsChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Properties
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

    /// <summary>Есть ли хоть один месяц с ненулевым капиталом; иначе «Нет данных».</summary>
    public bool HasData
    {
        get => _hasData;
        private set => SetProperty(ref _hasData, value);
    }
    #endregion

    #region Methods
    protected override async Task<Action> LoadCoreAsync()
    {
        var points = await _netWorth.GetHistoryAsync(_period.Current, _clock.Today);

        return () =>
        {
            var model = ChartFactory.CreateNetWorthLine(points);
            Series = model.Series;
            XAxes = model.XAxes;
            YAxes = model.YAxes;
            HasData = points.Any(p => p.Value != 0m);
        };
    } 
    #endregion
}