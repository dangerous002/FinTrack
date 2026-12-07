using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.Wpf.Services;

namespace FinTrack.Wpf.ViewModels;

public sealed class AccountsViewModel : PageViewModelBase
{
    private readonly IAccountService _accounts;
    private readonly IDialogService _dialogs;

    private bool _showArchived;
    private IReadOnlyList<AccountGroup> _groups = [];
    private decimal _totalBalance;

    public AccountsViewModel(IAccountService accounts, IDialogService dialogs, IMessenger messenger) : base("Счета")
    {
        _accounts = accounts;
        _dialogs = dialogs;

        LoadCommand = new AsyncRelayCommand(LoadAsync);
        AddCommand = new AsyncRelayCommand(AddAsync);
        EditCommand = new AsyncRelayCommand<AccountBalanceDto>(EditAsync);
        ArchiveCommand = new AsyncRelayCommand<AccountBalanceDto>(ArchiveAsync);
        DeleteCommand = new AsyncRelayCommand<AccountBalanceDto>(DeleteAsync);

        // static: лямбда не захватывает this, иначе мессенджер держал бы страницу в памяти (см. пояснение выше).
        messenger.Register<AccountsViewModel, AccountsChanged>(
            this,
            static (recipient, _) => recipient.LoadCommand.Execute(null));

        LoadCommand.Execute(null);
    }

    public IAsyncRelayCommand LoadCommand { get; }

    public IAsyncRelayCommand AddCommand { get; }

    public IAsyncRelayCommand<AccountBalanceDto> EditCommand { get; }

    public IAsyncRelayCommand<AccountBalanceDto> ArchiveCommand { get; }

    public IAsyncRelayCommand<AccountBalanceDto> DeleteCommand { get; }

    /// <summary>Счета, сгруппированные по типу (пустые группы скрыты).</summary>
    public IReadOnlyList<AccountGroup> Groups
    {
        get => _groups;
        private set => SetProperty(ref _groups, value);
    }

    /// <summary>«Всего на счетах»: сумма остатков неархивных счетов.</summary>
    public decimal TotalBalance
    {
        get => _totalBalance;
        private set => SetProperty(ref _totalBalance, value);
    }

    public bool ShowArchived
    {
        get => _showArchived;
        set
        {
            if (SetProperty(ref _showArchived, value))
            {
                LoadCommand.Execute(null);
            }
        }
    }

    private async Task LoadAsync()
    {
        var accounts = await _accounts.GetBalancesAsync(ShowArchived);

        Groups = BuildGroups(accounts);
        TotalBalance = accounts.Where(a => !a.IsArchived).Sum(a => a.Balance);
    }

    private async Task AddAsync()
    {
        // Результат диалога не нужен: после сохранения сервис пришлёт AccountsChanged, и список обновится сам.
        await _dialogs.ShowDialogAsync<AccountEditViewModel>();
    }

    private async Task EditAsync(AccountBalanceDto? account)
    {
        if (account is null)
        {
            return;
        }

        await _dialogs.ShowDialogAsync<AccountEditViewModel>(form => form.Load(account));
    }

    private async Task ArchiveAsync(AccountBalanceDto? account)
    {
        if (account is null)
        {
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            "Архивация счёта",
            $"Архивировать счёт «{account.Name}»? История операций сохранится.");
        if (!confirmed)
        {
            return;
        }

        await RunAsync(() => _accounts.ArchiveAsync(account.Id));
    }

    private async Task DeleteAsync(AccountBalanceDto? account)
    {
        if (account is null)
        {
            return;
        }

        var confirmed = await _dialogs.ConfirmAsync(
            "Удаление счёта",
            $"Удалить счёт «{account.Name}»? Это действие нельзя отменить.");
        if (!confirmed)
        {
            return;
        }

        await RunAsync(() => _accounts.DeleteAsync(account.Id));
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

    private static IReadOnlyList<AccountGroup> BuildGroups(IReadOnlyList<AccountBalanceDto> accounts)
    {
        var groups = new List<AccountGroup>();

        foreach (var type in new[] { AccountType.Debit, AccountType.Savings, AccountType.Deposit })
        {
            var items = accounts.Where(a => a.Type == type).ToList();
            if (items.Count > 0)
            {
                groups.Add(new AccountGroup(
                    GroupTitle(type),
                    items.Where(a => !a.IsArchived).Sum(a => a.Balance),
                    items));
            }
        }

        return groups;
    }

    private static string GroupTitle(AccountType type) => type switch
    {
        AccountType.Debit => "Дебетовые",
        AccountType.Savings => "Накопительные",
        AccountType.Deposit => "Вклады",
        _ => type.ToString()
    };
}