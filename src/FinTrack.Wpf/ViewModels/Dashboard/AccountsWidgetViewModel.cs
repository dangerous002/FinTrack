using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Счета»: пять самых крупных активных счетов и общая сумма.</summary>
public sealed class AccountsWidgetViewModel : ReloadableViewModel
{
    #region Fields
    private const int MaxItems = 5;
    private readonly IAccountService _accounts;
    private IReadOnlyList<AccountBalanceDto> _items = [];
    private decimal _total;
    private int _hiddenCount;
    #endregion

    #region Constructor
    public AccountsWidgetViewModel(IAccountService accounts, IMessenger messenger)
    {
        _accounts = accounts;

        ReloadOn<AccountsChanged>(messenger);
        // Остатки меняются от любой операции.
        ReloadOn<TransactionsChanged>(messenger);

        LoadCommand.Execute(null);
    }
    #endregion

    #region Properties
    /// <summary>До пяти счетов по убыванию остатка.</summary>
    public IReadOnlyList<AccountBalanceDto> Items
    {
        get => _items;
        private set
        {
            if (SetProperty(ref _items, value))
                OnPropertyChanged(nameof(HasItems));
        }
    }

    public bool HasItems => Items.Count > 0;

    /// <summary>Сумма остатков всех активных счетов (в том числе не поместившихся в список).</summary>
    public decimal Total
    {
        get => _total;
        private set => SetProperty(ref _total, value);
    }

    /// <summary>Сколько счетов не поместилось в список («и ещё 2»).</summary>
    public int HiddenCount
    {
        get => _hiddenCount;
        private set
        {
            if (SetProperty(ref _hiddenCount, value))
                OnPropertyChanged(nameof(HasHidden));
        }
    }

    public bool HasHidden => HiddenCount > 0;
    #endregion

    #region Methods
    protected override async Task<Action> LoadCoreAsync()
    {
        var accounts = await _accounts.GetBalancesAsync(includeArchived: false);

        var ordered = accounts
            .OrderByDescending(a => a.Balance)
            .ThenBy(a => a.Name)
            .ToList();

        return () =>
        {
            Items = ordered.Take(MaxItems).ToList();
            Total = ordered.Sum(a => a.Balance);
            HiddenCount = Math.Max(0, ordered.Count - MaxItems);
        };
    } 
    #endregion
}