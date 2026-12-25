using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.Wpf.Services;

namespace FinTrack.Wpf.ViewModels;

public sealed class TransactionsViewModel : PageViewModelBase
{
    #region Fields
    private readonly ITransactionService _transactions;
    private readonly IAccountService _accounts;
    private readonly ICategoryService _categories;
    private readonly IDialogService _dialogs;
    private IReadOnlyList<TransactionItem> _items = [];
    private int _foundCount;
    private decimal _totalIncome;
    private decimal _totalExpense;
    #endregion

    #region Constructor
    public TransactionsViewModel(
    ITransactionService transactions,
    IAccountService accounts,
    ICategoryService categories,
    IDialogService dialogs,
    IMessenger messenger) : base("Операции")
    {
        _transactions = transactions;
        _accounts = accounts;
        _categories = categories;
        _dialogs = dialogs;

        Filter = new TransactionFilterViewModel();
        Filter.Changed += OnFilterChanged;

        // Параллельные запуски разрешены: иначе обновление списков пропадало бы, пока идёт предыдущее.
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);
        AddCommand = new AsyncRelayCommand(AddAsync);
        EditCommand = new AsyncRelayCommand<TransactionDto>(EditAsync);
        DeleteCommand = new AsyncRelayCommand<TransactionDto>(DeleteAsync);
        ResetFilterCommand = new RelayCommand(Filter.Reset);

        // Новая операция меняет только таблицу: перезагружаем её базовой командой.
        ReloadOn<TransactionsChanged>(messenger);

        // Счета и категории меняют ещё и списки в панели фильтров.
        // static: лямбда не захватывает this, мессенджер не удерживает страницу в памяти.
        messenger.Register<TransactionsViewModel, AccountsChanged>(this, static (recipient, _) => recipient.RefreshCommand.Execute(null));
        messenger.Register<TransactionsViewModel, CategoriesChanged>(this, static (recipient, _) => recipient.RefreshCommand.Execute(null));

        RefreshCommand.Execute(null);
    }
    #endregion

    #region Commands
    public IAsyncRelayCommand RefreshCommand { get; }
    public IAsyncRelayCommand AddCommand { get; }
    public IAsyncRelayCommand<TransactionDto> EditCommand { get; }
    public IAsyncRelayCommand<TransactionDto> DeleteCommand { get; }
    public IRelayCommand ResetFilterCommand { get; }
    #endregion

    #region Properties
    public TransactionFilterViewModel Filter { get; }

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
    #endregion

    #region Methods
    private void OnFilterChanged(object? sender, EventArgs e) => LoadCommand.Execute(null);

    /// <summary>Таблица по текущему фильтру; устаревшие ответы отсекает база.</summary>
    protected override async Task<Action> LoadCoreAsync()
    {
        var transactions = await _transactions.QueryAsync(Filter.ToFilter());

        var items = transactions.Select(t => new TransactionItem(t)).ToList();
        var income = transactions.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        var expense = transactions.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);

        return () =>
        {
            Items = items;
            FoundCount = transactions.Count;
            TotalIncome = income;
            TotalExpense = expense;
        };
    }

    /// <summary>Списки для панели фильтров и затем сама таблица.</summary>
    private async Task RefreshAsync()
    {
        var accounts = await _accounts.GetBalancesAsync(includeArchived: true);
        var categories = await _categories.GetAllAsync(includeArchived: true);
        Filter.SetOptions(accounts, categories);

        await LoadCommand.ExecuteAsync(null);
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

        var amount = transaction.Amount.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
        var confirmed = await _dialogs.ConfirmDeleteAsync("операции", "операцию", $"{transaction.Date:dd.MM.yyyy}, {amount} ₽");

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
    #endregion
}