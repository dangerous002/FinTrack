using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Wpf.Converters;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Инвестиции»: стоимость портфелей и прибыль (убыток) по неархивным портфелям.</summary>
public sealed class InvestmentsWidgetViewModel : ReloadableViewModel
{
    #region Fields
    private readonly IPortfolioService _portfolios;
    private string _valueText = string.Empty;
    private string _investedText = string.Empty;
    private string _profitText = string.Empty;
    private bool _isProfit;
    private bool _isLoss;
    private bool _hasData;
    #endregion

    #region Constructor
    public InvestmentsWidgetViewModel(IPortfolioService portfolios, IMessenger messenger)
    {
        _portfolios = portfolios;

        // Сделка, новая цена, позиция или портфель меняют стоимость.
        ReloadOn<InvestmentsChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Properties
    public string ValueText
    {
        get => _valueText;
        private set => SetProperty(ref _valueText, value);
    }

    public string InvestedText
    {
        get => _investedText;
        private set => SetProperty(ref _investedText, value);
    }

    /// <summary>«+250,00 ₽ (+25,0 %)»; прочерк, если вложений нет.</summary>
    public string ProfitText
    {
        get => _profitText;
        private set => SetProperty(ref _profitText, value);
    }

    // Те же имена, что на экране «Инвестиции»: один стиль цвета прибыли.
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

    /// <summary>Есть ли вложения; иначе в виджете показывается «Нет данных».</summary>
    public bool HasData
    {
        get => _hasData;
        private set
        {
            if (SetProperty(ref _hasData, value))
                OnPropertyChanged(nameof(HasNoData));
        }
    }

    public bool HasNoData => !HasData;
    #endregion

    #region Methods
    protected override async Task<Action> LoadCoreAsync()
    {
        var summaries = await _portfolios.GetSummariesAsync(includeArchived: false);

        var invested = summaries.Sum(s => s.Invested);
        var value = summaries.Sum(s => s.Value);
        var profit = value - invested;
        decimal? percent = invested > 0m ? profit / invested * 100m : null;

        return () =>
        {
            ValueText = MoneyConverter.FormatMoney(value);
            InvestedText = MoneyConverter.FormatMoney(invested);
            ProfitText = InvestmentFormats.Profit(invested, value, profit, percent);
            IsProfit = profit > 0m;
            IsLoss = profit < 0m;
            HasData = invested > 0m || value > 0m;
        };
    } 
    #endregion
}