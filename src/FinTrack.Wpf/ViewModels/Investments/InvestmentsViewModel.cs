using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Services;

namespace FinTrack.Wpf.ViewModels;

public sealed class InvestmentsViewModel : PageViewModelBase
{
    #region Fields
    private readonly IPortfolioService _portfolios;
    private readonly IDialogService _dialogs;
    private bool _showArchived;
    private IReadOnlyList<PortfolioItem> _items = [];
    private string _totalValueText = string.Empty;
    private string _totalInvestedText = string.Empty;
    private string _totalProfitText = string.Empty;
    private bool _isProfit;
    private bool _isLoss;
    #endregion

    #region Constructor
    public InvestmentsViewModel(IPortfolioService portfolios, IDialogService dialogs, IMessenger messenger) : base("Инвестиции")
    {
        _portfolios = portfolios;
        _dialogs = dialogs;

        AddPortfolioCommand = new AsyncRelayCommand(AddPortfolioAsync);
        EditPortfolioCommand = new AsyncRelayCommand<PortfolioItem>(EditPortfolioAsync);
        ArchivePortfolioCommand = new AsyncRelayCommand<PortfolioItem>(ArchivePortfolioAsync);
        DeletePortfolioCommand = new AsyncRelayCommand<PortfolioItem>(DeletePortfolioAsync);

        AddPositionCommand = new AsyncRelayCommand<PortfolioItem>(AddPositionAsync);
        EditPositionCommand = new AsyncRelayCommand<PositionRowItem>(EditPositionAsync);
        SetPriceCommand = new AsyncRelayCommand<PositionRowItem>(SetPriceAsync);
        ArchivePositionCommand = new AsyncRelayCommand<PositionRowItem>(ArchivePositionAsync);
        DeletePositionCommand = new AsyncRelayCommand<PositionRowItem>(DeletePositionAsync);

        BuyCommand = new AsyncRelayCommand<PositionRowItem>(position => DealAsync(position, DealType.Buy));
        SellCommand = new AsyncRelayCommand<PositionRowItem>(position => DealAsync(position, DealType.Sell));

        // Сделка, цена, позиция или портфель изменились: таблица перезагружается сама.
        ReloadOn<InvestmentsChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Commands
    public IAsyncRelayCommand AddPortfolioCommand { get; }
    public IAsyncRelayCommand<PortfolioItem> EditPortfolioCommand { get; }
    public IAsyncRelayCommand<PortfolioItem> ArchivePortfolioCommand { get; }
    public IAsyncRelayCommand<PortfolioItem> DeletePortfolioCommand { get; }
    public IAsyncRelayCommand<PortfolioItem> AddPositionCommand { get; }
    public IAsyncRelayCommand<PositionRowItem> EditPositionCommand { get; }
    public IAsyncRelayCommand<PositionRowItem> SetPriceCommand { get; }
    public IAsyncRelayCommand<PositionRowItem> ArchivePositionCommand { get; }
    public IAsyncRelayCommand<PositionRowItem> DeletePositionCommand { get; }
    public IAsyncRelayCommand<PositionRowItem> BuyCommand { get; }
    public IAsyncRelayCommand<PositionRowItem> SellCommand { get; }
    #endregion

    #region Properties
    public bool ShowArchived
    {
        get => _showArchived;
        set
        {
            if (SetProperty(ref _showArchived, value))
                LoadCommand.Execute(null);
        }
    }

    public IReadOnlyList<PortfolioItem> Portfolios
    {
        get => _items;
        private set
        {
            if (SetProperty(ref _items, value))
                OnPropertyChanged(nameof(IsEmpty));
        }
    }

    /// <summary>Портфелей нет: на экране показывается подсказка.</summary>
    public bool IsEmpty => Portfolios.Count == 0;

    // Итоги считаются по неархивным портфелям.
    public string TotalValueText
    {
        get => _totalValueText;
        private set => SetProperty(ref _totalValueText, value);
    }

    public string TotalInvestedText
    {
        get => _totalInvestedText;
        private set => SetProperty(ref _totalInvestedText, value);
    }

    public string TotalProfitText
    {
        get => _totalProfitText;
        private set => SetProperty(ref _totalProfitText, value);
    }

    // Те же имена, что у PortfolioItem и PositionRowItem: один стиль цвета прибыли работает для всех.
    public bool IsProfit
    {
        get => _isProfit;
        private set => SetProperty(ref _isProfit, value);
    }

    public bool IsLoss
    {
        get => _isLoss;
        private set => SetProperty(ref _isLoss, value);
    }
    #endregion

    #region Methods
    protected override async Task<Action> LoadCoreAsync()
    {
        var summaries = await _portfolios.GetSummariesAsync(ShowArchived);

        var items = summaries.Select(s => new PortfolioItem(s)).ToList();

        var active = summaries.Where(s => !s.IsArchived).ToList();
        var invested = active.Sum(s => s.Invested);
        var value = active.Sum(s => s.Value);
        var profit = value - invested;
        decimal? percent = invested > 0m ? profit / invested * 100m : null;

        return () =>
        {
            Portfolios = items;
            TotalInvestedText = MoneyConverter.FormatMoney(invested);
            TotalValueText = MoneyConverter.FormatMoney(value);
            TotalProfitText = InvestmentFormats.Profit(invested, value, profit, percent);
            IsProfit = profit > 0m;
            IsLoss = profit < 0m;
        };
    }

    // ---------- Портфели ----------

    private async Task AddPortfolioAsync()
    {
        // Результат диалога не нужен: после сохранения сервис пришлёт InvestmentsChanged.
        await _dialogs.ShowDialogAsync<PortfolioEditViewModel>();
    }

    private async Task EditPortfolioAsync(PortfolioItem? portfolio)
    {
        if (portfolio is null)
            return;

        await _dialogs.ShowDialogAsync<PortfolioEditViewModel>(form => form.Load(portfolio.Summary));
    }

    private async Task ArchivePortfolioAsync(PortfolioItem? portfolio)
    {
        if (portfolio is null)
            return;

        var confirmed = await _dialogs.ConfirmArchiveAsync(
                                    "портфеля", "портфель", portfolio.Name,
                                    "Вместе с ним архивируются позиции; остаток во всех позициях должен быть продан.");

        if (!confirmed)
            return;

        await RunAsync(() => _portfolios.ArchivePortfolioAsync(portfolio.Id));
    }

    private async Task DeletePortfolioAsync(PortfolioItem? portfolio)
    {
        if (portfolio is null)
            return;

        var confirmed = await _dialogs.ConfirmDeleteAsync("портфеля", "портфель", portfolio.Name);

        if (!confirmed)
            return;

        await RunAsync(() => _portfolios.DeletePortfolioAsync(portfolio.Id));
    }

    // ---------- Позиции и сделки ----------

    private async Task AddPositionAsync(PortfolioItem? portfolio)
    {
        if (portfolio is null)
            return;

        await _dialogs.ShowDialogAsync<PositionEditViewModel>(form => form.ForPortfolio(portfolio.Id));
    }

    private async Task EditPositionAsync(PositionRowItem? position)
    {
        if (position is null)
            return;

        await _dialogs.ShowDialogAsync<PositionEditViewModel>(form => form.Load(position.Position));
    }

    private async Task SetPriceAsync(PositionRowItem? position)
    {
        if (position is null)
            return;

        await _dialogs.ShowDialogAsync<PriceEditViewModel>(form => form.Load(position.Position));
    }

    private async Task DealAsync(PositionRowItem? position, DealType type)
    {
        if (position is null)
            return;

        await _dialogs.ShowDialogAsync<DealEditViewModel>(form => form.Start(position.Position, type));
    }

    private async Task ArchivePositionAsync(PositionRowItem? position)
    {
        if (position is null)
            return;

        var confirmed = await _dialogs.ConfirmArchiveAsync("позиции", "позицию", position.Name, "История сделок сохранится.");

        if (!confirmed)
            return;

        await RunAsync(() => _portfolios.ArchivePositionAsync(position.Position.Id));
    }

    private async Task DeletePositionAsync(PositionRowItem? position)
    {
        if (position is null)
            return;

        var confirmed = await _dialogs.ConfirmDeleteAsync("позиции", "позицию", position.Name);

        if (!confirmed)
            return;

        await RunAsync(() => _portfolios.DeletePositionAsync(position.Position.Id));
    }

    /// <summary>Выполняет действие сервиса; нарушение правила показывается пользователю сообщением.</summary>
    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            _dialogs.ShowError(ex.Message);
        }
    } 
    #endregion
}