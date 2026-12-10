using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Fintrack.Application.Dto;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.Wpf.Services;

namespace FinTrack.Wpf.ViewModels;

public sealed class TransactionsViewModel : PageViewModelBase
{
    private readonly ITransactionService _transactions;
    private readonly IAccountService _accounts;
    private readonly ICategoryService _categories;
    private readonly IDialogService _dialogs;

    private IReadOnlyList<TransactionItem> _items = [];
    private int _foundCount;
    private decimal _totalIncome;
    private decimal _totalExpense;
    private int _loadVersion;

    public TransactionsViewModel(
        ITransactionService transactions,
        IAccountService accounts,
        ICategoryService categories,
        IDialogService dialogs,
        IMessenger messenger)           : base("Операции")
    {
        _transactions = transactions;
        _accounts = accounts;
        _categories = categories;
        _dialogs = dialogs;

        Filter = new TransactionFilterViewModel();
        Filter.Changed += OnFilterChanged;

        // Параллельные запуски разрешены: иначе загрузка по новому фильтру пропадала бы,
        // пока идёт предыдущая. Устаревшие ответы отсекает номер загрузки.
        LoadItemsCommand = new AsyncRelayCommand(LoadItemsAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);
        AddCommand = new AsyncRelayCommand(AddAsync);
        EditCommand = new AsyncRelayCommand<TransactionDto>(EditAsync);
        DeleteCommand = new AsyncRelayCommand<TransactionDto>(DeleteAsync);
        ResetFilterCommand = new RelayCommand(Filter.Reset);

        // static: лямбда не захватывает this, мессенджер не удерживает страницу в памяти.
        messenger.Register<TransactionsViewModel, TransactionsChanged>(this, static (recipient, _) => recipient.LoadItemsCommand.Execute(null));
        messenger.Register<TransactionsViewModel, AccountsChanged>(this, static (recipient, _) => recipient.RefreshCommand.Execute(null));
        messenger.Register<TransactionsViewModel, CategoriesChanged>(this, static (recipient, _) => recipient.RefreshCommand.Execute(null));

        RefreshCommand.Execute(null);
    }

    public TransactionFilterViewModel Filter { get; }

    public IAsyncRelayCommand LoadItemsCommand { get; }

    public IAsyncRelayCommand RefreshCommand { get; }

    public IAsyncRelayCommand AddCommand { get; }

    public IAsyncRelayCommand<TransactionDto> EditCommand { get; }

    public IAsyncRelayCommand<TransactionDto> DeleteCommand { get; }

    public IRelayCommand ResetFilterCommand { get; }

    public IReadOnlyList<TransactionItem> Items
    {
        get => _items;
        private set => SetProperty(ref _items, value);
    }

    public int FoundCount
    {
        get => _foundCount;
        private set => SetProperty(ref _foundCount, value);
    }

    public decimal TotalIncome
    {
        get => _totalIncome;
        private set => SetProperty(ref _totalIncome, value);
    }

    public decimal TotalExpense
    {
        get => _totalExpense;
        private set => SetProperty(ref _totalExpense, value);
    }

    private void OnFilterChanged(object? sender, EventArgs e) => LoadItemsCommand.Execute(null);

    /// <summary>Списки для панели фильтров и сама таблица.</summary>
    private async Task RefreshAsync()
    {
        var accounts = await _accounts.GetBalancesAsync(includeArchived: true);
        var categories = await _categories.GetAllAsync(includeArchived: true);
        Filter.SetOptions(accounts, categories);

        await LoadItemsAsync();
    }

    private async Task LoadItemsAsync()
    {
        var version = ++_loadVersion;

        var transactions = await _transactions.QueryAsync(Filter.ToFilter());

        // Пока шёл запрос, мог начаться новый: старый ответ уже не нужен.
        if (version != _loadVersion)
            return;

        Items = transactions.Select(t => new TransactionItem(t)).ToList();
        FoundCount = transactions.Count;
        TotalIncome = transactions.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        TotalExpense = transactions.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);
    }

    private async Task AddAsync()
    {
        await _dialogs.ShowDialogAsync<TransactionEditViewModel>();
    }

    private async Task EditAsync(TransactionDto? transaction)
    {
        if (transaction is null)
            return;

        await _dialogs.ShowDialogAsync<TransactionEditViewModel>(form => form.Load(transaction));
    }

    private async Task DeleteAsync(TransactionDto? transaction)
    {
        if (transaction is null)
            return;

        var confirmed = await _dialogs.ConfirmAsync("Удаление операции", $"Удалить операцию от {transaction.Date:dd.MM.yyyy} на сумму {transaction.Amount:0.00}? Это действие нельзя отменить.");
        
        if (!confirmed)
            return;

        try
        {
            await _transactions.DeleteAsync(transaction.Id);
        }
        catch (Exception ex) when (ex is BusinessRuleException or NotFoundException)
        {
            _dialogs.ShowError(ex.Message);
        }
    }
}