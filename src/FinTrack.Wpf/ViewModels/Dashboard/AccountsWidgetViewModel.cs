using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;

namespace FinTrack.Wpf.ViewModels.Dashboard;

/// <summary>Виджет «Счета»: пять самых крупных активных счетов и общая сумма.</summary>
public sealed class AccountsWidgetViewModel : ViewModelBase
{
    private const int MaxItems = 5;

    private readonly IAccountService _accounts;

    // Номер последней начатой загрузки: ответ более старого запроса не должен затирать свежий.
    private int _loadVersion;

    private IReadOnlyList<AccountBalanceDto> _items = [];
    private decimal _total;
    private int _hiddenCount;

    public AccountsWidgetViewModel(IAccountService accounts, IMessenger messenger)
    {
        _accounts = accounts;

        LoadCommand = new AsyncRelayCommand(LoadAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);

        // static: лямбда не захватывает this, иначе мессенджер держал бы виджет в памяти.
        messenger.Register<AccountsWidgetViewModel, AccountsChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));
        // Остатки меняются от любой операции.
        messenger.Register<AccountsWidgetViewModel, TransactionsChanged>(
            this, static (recipient, _) => recipient.LoadCommand.Execute(null));

        LoadCommand.Execute(null);
    }

    public IAsyncRelayCommand LoadCommand { get; }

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

    private async Task LoadAsync()
    {
        var version = ++_loadVersion;

        var accounts = await _accounts.GetBalancesAsync(includeArchived: false);
        if (version != _loadVersion)
            return;

        var ordered = accounts
            .OrderByDescending(a => a.Balance)
            .ThenBy(a => a.Name)
            .ToList();

        Items = ordered.Take(MaxItems).ToList();
        Total = ordered.Sum(a => a.Balance);
        HiddenCount = Math.Max(0, ordered.Count - MaxItems);
    }
}