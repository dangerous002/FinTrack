using CommunityToolkit.Mvvm.Input;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace FinTrack.Wpf.ViewModels;

public sealed class TransactionEditViewModel : EditViewModelBase
{
    #region Fields
    // Десятичный разделитель — запятая; пробелы в записи суммы допускаются и отбрасываются.
    private static readonly NumberFormatInfo AmountFormat = new() { NumberDecimalSeparator = "," };
    private readonly ITransactionService _transactions;
    private readonly IAccountService _accounts;
    private readonly ICategoryService _categories;
    private IReadOnlyList<AccountBalanceDto> _allAccounts = [];
    private IReadOnlyList<CategoryDto> _allCategories = [];
    private int? _editingId;
    private TransactionType _type = TransactionType.Expense;
    private DateTime? _date = DateTime.Today;
    private string _amountText = string.Empty;
    private int? _accountId;
    private int? _targetAccountId;
    private int? _categoryId;
    private string? _note;
    private IReadOnlyList<AccountBalanceDto> _accountOptions = [];
    private IReadOnlyList<AccountBalanceDto> _targetAccountOptions = [];
    private IReadOnlyList<CategoryOption> _categoryOptions = [];
    #endregion

    #region Constructor
    public TransactionEditViewModel(ITransactionService transactions, IAccountService accounts, ICategoryService categories)
    {
        _transactions = transactions;
        _accounts = accounts;
        _categories = categories;

        LoadOptionsCommand = new AsyncRelayCommand(LoadOptionsAsync);
        LoadOptionsCommand.Execute(null);
    }
    #endregion

    #region Commands
    public IAsyncRelayCommand LoadOptionsCommand { get; }
    #endregion

    #region Properties
    public override string Title => _editingId is not null ? "Изменение операции" : "Новая операция";

    // ---------- Тип операции ----------

    public TransactionType Type
    {
        get => _type;
        private set
        {
            if (SetProperty(ref _type, value))
            {
                OnPropertyChanged(nameof(IsExpense));
                OnPropertyChanged(nameof(IsIncome));
                OnPropertyChanged(nameof(IsTransfer));
            }
        }
    }

    // Переключатель «Расход / Доход / Перевод» привязан к этим свойствам.
    public bool IsExpense
    {
        get => Type == TransactionType.Expense;
        set
        {
            if (value)
                ChangeType(TransactionType.Expense);
        }
    }

    public bool IsIncome
    {
        get => Type == TransactionType.Income;
        set
        {
            if (value)
                ChangeType(TransactionType.Income);
        }
    }

    public bool IsTransfer
    {
        get => Type == TransactionType.Transfer;
        set
        {
            if (value)
                ChangeType(TransactionType.Transfer);
        }
    }

    // ---------- Поля формы ----------

    [Required(ErrorMessage = "Укажите дату.")]
    public DateTime? Date
    {
        get => _date;
        set => SetProperty(ref _date, value, true);
    }

    [Required(ErrorMessage = "Введите сумму.")]
    public string AmountText
    {
        get => _amountText;
        set => SetProperty(ref _amountText, value, true);
    }

    public int? AccountId
    {
        get => _accountId;
        set
        {
            if (SetProperty(ref _accountId, value))
                RefreshOptions(); // «Куда» не должен совпадать с «Откуда»
        }
    }

    public int? TargetAccountId
    {
        get => _targetAccountId;
        set => SetProperty(ref _targetAccountId, value);
    }

    public int? CategoryId
    {
        get => _categoryId;
        set => SetProperty(ref _categoryId, value);
    }

    [MaxLength(500, ErrorMessage = "Комментарий не длиннее 500 символов.")]
    public string? Note
    {
        get => _note;
        set => SetProperty(ref _note, value, true);
    }

    // ---------- Списки выбора ----------

    public IReadOnlyList<AccountBalanceDto> AccountOptions
    {
        get => _accountOptions;
        private set => SetProperty(ref _accountOptions, value);
    }

    public IReadOnlyList<AccountBalanceDto> TargetAccountOptions
    {
        get => _targetAccountOptions;
        private set => SetProperty(ref _targetAccountOptions, value);
    }

    public IReadOnlyList<CategoryOption> CategoryOptions
    {
        get => _categoryOptions;
        private set => SetProperty(ref _categoryOptions, value);
    }
    #endregion

    #region Methods
    /// <summary>Режим «изменение»: форма заполняется данными существующей операции.</summary>
    public void Load(TransactionDto transaction)
    {
        _editingId = transaction.Id;

        Type = transaction.Type;
        Date = transaction.Date.ToDateTime(TimeOnly.MinValue);
        AmountText = transaction.Amount.ToString("0.00", AmountFormat);
        AccountId = transaction.AccountId;
        TargetAccountId = transaction.TargetAccountId;
        CategoryId = transaction.CategoryId;
        Note = transaction.Note;

        RefreshOptions();
        OnPropertyChanged(nameof(Title));
    }

    protected override async Task SaveAsync()
    {
        if (!TryParseAmount(AmountText, out var amount))
            throw new BusinessRuleException("Сумма должна быть числом, например 1250,50.");

        if (Date is not { } date)
            throw new BusinessRuleException("Укажите дату.");

        if (AccountId is not { } accountId)
            throw new BusinessRuleException(IsTransfer ? "Выберите счёт, с которого переводятся деньги." : "Выберите счёт.");

        // Лишнее для типа не отправляем: у перевода нет категории, у дохода и расхода нет счёта назначения.
        int? targetAccountId = IsTransfer ? TargetAccountId : null;
        int? categoryId = IsTransfer ? null : CategoryId;

        if (_editingId is { } id)
            await _transactions.UpdateAsync(new UpdateTransactionRequest(id, DateOnly.FromDateTime(date), amount, Type, accountId, targetAccountId, categoryId, Note));
        else
            await _transactions.CreateAsync(new CreateTransactionRequest(DateOnly.FromDateTime(date), amount, Type, accountId, targetAccountId, categoryId, Note));
    }

    private async Task LoadOptionsAsync()
    {
        _allAccounts = await _accounts.GetBalancesAsync(includeArchived: true);
        _allCategories = await _categories.GetAllAsync(includeArchived: true);
        RefreshOptions();
    }

    /// <summary>Пользователь переключил тип: сбрасываем то, что для нового типа не подходит.</summary>
    private void ChangeType(TransactionType type)
    {
        if (Type == type)
            return;

        Type = type;
        CategoryId = null;

        if (type != TransactionType.Transfer)
        {
            TargetAccountId = null;

            // Правило 3: на недебетовом счёте доходов и расходов нет.
            var account = _allAccounts.FirstOrDefault(a => a.Id == AccountId);
            if (account is not null && account.Type != AccountType.Debit)
                AccountId = null;
        }

        RefreshOptions();
    }

    /// <summary>Пересобирает списки выбора по текущему типу и выбранному счёту.</summary>
    private void RefreshOptions()
    {
        var isTransfer = Type == TransactionType.Transfer;

        // Архивный счёт или категорию показываем, только если они уже выбраны (изменение старой операции).
        AccountOptions = _allAccounts
            .Where(a => (!a.IsArchived || a.Id == AccountId) && (isTransfer || a.Type == AccountType.Debit))
            .ToList();

        TargetAccountOptions = _allAccounts
            .Where(a => a.Id != AccountId && (!a.IsArchived || a.Id == TargetAccountId))
            .ToList();

        var kind = Type == TransactionType.Income ? CategoryKind.Income : CategoryKind.Expense;
        CategoryOptions = CategoryOption.Build(_allCategories
            .Where(c => c.Kind == kind && (!c.IsArchived || c.Id == CategoryId))
            .ToList());
    }

    private static bool TryParseAmount(string text, out decimal amount)
    {
        var normalized = text
            .Replace(" ", string.Empty)
            .Replace("\u00A0", string.Empty)
            .Replace('.', ',');

        return decimal.TryParse(
            normalized,
            NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            AmountFormat,
            out amount);
    } 
    #endregion
}