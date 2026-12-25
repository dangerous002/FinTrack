using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Имущество»: стоимость непроданного, сколько вещей и прибыль от продаж.</summary>
public sealed class AssetsWidgetViewModel : ReloadableViewModel
{
    #region Fields
    private readonly IAssetService _assets;
    private string _valueText = string.Empty;
    private string _countText = string.Empty;
    private string _profitText = string.Empty;
    private bool _hasData;
    private bool _isProfit;
    private bool _isLoss;
    #endregion

    #region Constructor
    public AssetsWidgetViewModel(IAssetService assets, IMessenger messenger)
    {
        _assets = assets;

        // Продажа тоже шлёт AssetsChanged, поэтому отдельная подписка на операции не нужна.
        ReloadOn<AssetsChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Properties
    /// <summary>Стоимость имущества «На складе» и «В продаже».</summary>
    public string ValueText
    {
        get => _valueText;
        private set => SetProperty(ref _valueText, value);
    }

    /// <summary>«Не продано: 2».</summary>
    public string CountText
    {
        get => _countText;
        private set => SetProperty(ref _countText, value);
    }

    /// <summary>«Прибыль от продаж: +15 000,00 ₽»; пусто, пока прибыли и убытка нет.</summary>
    public string ProfitText
    {
        get => _profitText;
        private set => SetProperty(ref _profitText, value);
    }

    /// <summary>Есть ли хоть одна вещь (в том числе проданная); иначе «Имущества пока нет».</summary>
    public bool HasData
    {
        get => _hasData;
        private set => SetProperty(ref _hasData, value);
    }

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
        // Два независимых запроса идут параллельно.
        var listTask = _assets.GetAllAsync();
        var summaryTask = _assets.GetSummaryAsync();
        await Task.WhenAll(listTask, summaryTask);

        var total = (await listTask).Count;
        var summary = await summaryTask;

        return () =>
        {
            HasData = total > 0;
            ValueText = MoneyConverter.FormatMoney(summary.Value);
            CountText = $"Не продано: {summary.ActiveCount}";
            ProfitText = summary.SoldProfit == 0m
                ? string.Empty
                : $"Прибыль от продаж: {TextFormats.SignedMoney(summary.SoldProfit)}";
            IsProfit = summary.SoldProfit > 0m;
            IsLoss = summary.SoldProfit < 0m;
        };
    } 
    #endregion
}