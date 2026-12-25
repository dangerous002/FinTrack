using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Создание и изменение цели. Привязка (счёт или портфель) выбирается при создании и потом не меняется.</summary>
public sealed class GoalEditViewModel : EditViewModelBase
{
    #region Fields
    private const int DefaultTermMonths = 6;
    private readonly IGoalService _goals;
    private readonly IAccountService _accounts;
    private readonly IPortfolioService _portfolios;
    private int? _editingId;
    private string _name = string.Empty;
    private string _targetText = string.Empty;
    private DateTime? _deadline;
    private bool _bindToAccount = true;
    private int? _accountId;
    private int? _portfolioId;
    private string _bindingCaption = string.Empty;
    private IReadOnlyList<AccountBalanceDto> _accountOptions = [];
    private IReadOnlyList<PortfolioSummary> _portfolioOptions = [];
    #endregion

    #region Constructor
    public GoalEditViewModel(IGoalService goals, IAccountService accounts, IPortfolioService portfolios, IClock clock)
    {
        _goals = goals;
        _accounts = accounts;
        _portfolios = portfolios;
        _deadline = clock.Today.AddMonths(DefaultTermMonths).ToDateTime(TimeOnly.MinValue);

        LoadOptionsCommand = new AsyncRelayCommand(LoadOptionsAsync);
        LoadOptionsCommand.Execute(null);
    }
    #endregion

    #region Commands
    public IAsyncRelayCommand LoadOptionsCommand { get; }
    #endregion

    #region Properies
    public override string Title => IsEditing ? "Изменение цели" : "Новая цель";
    public bool IsEditing => _editingId is not null;

    [Required(ErrorMessage = "Введите название цели.")]
    [MaxLength(100, ErrorMessage = "Название не длиннее 100 символов.")]
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value, true);
    }

    [Required(ErrorMessage = "Введите целевую сумму.")]
    public string TargetText
    {
        get => _targetText;
        set => SetProperty(ref _targetText, value, true);
    }

    [Required(ErrorMessage = "Укажите срок.")]
    public DateTime? Deadline
    {
        get => _deadline;
        set => SetProperty(ref _deadline, value, true);
    }

    // Переключатель «Счёт / Портфель» привязан к этим свойствам.
    public bool IsAccountBinding
    {
        get => _bindToAccount;
        set { if (value) SetBinding(true); }
    }

    public bool IsPortfolioBinding
    {
        get => !_bindToAccount;
        set { if (value) SetBinding(false); }
    }

    public int? AccountId
    {
        get => _accountId;
        set => SetProperty(ref _accountId, value);
    }

    public int? PortfolioId
    {
        get => _portfolioId;
        set => SetProperty(ref _portfolioId, value);
    }

    /// <summary>Счета для привязки: накопительные и вклады, не архивные (ТЗ 4.1.6).</summary>
    public IReadOnlyList<AccountBalanceDto> AccountOptions
    {
        get => _accountOptions;
        private set
        {
            if (SetProperty(ref _accountOptions, value))
                OnPropertyChanged(nameof(ShowNoAccountsHint));
        }
    }

    public IReadOnlyList<PortfolioSummary> PortfolioOptions
    {
        get => _portfolioOptions;
        private set
        {
            if (SetProperty(ref _portfolioOptions, value))
                OnPropertyChanged(nameof(ShowNoPortfoliosHint));
        }
    }

    // При изменении привязку менять нельзя: показывается только подпись.
    public bool IsBindingEditable => !IsEditing;
    public bool ShowAccountPicker => IsBindingEditable && _bindToAccount;
    public bool ShowPortfolioPicker => IsBindingEditable && !_bindToAccount;
    public bool ShowNoAccountsHint => ShowAccountPicker && AccountOptions.Count == 0;
    public bool ShowNoPortfoliosHint => ShowPortfolioPicker && PortfolioOptions.Count == 0;

    /// <summary>«Привязка: счёт «Накопительный»» (режим изменения).</summary>
    public string BindingCaption
    {
        get => _bindingCaption;
        private set => SetProperty(ref _bindingCaption, value);
    }
    #endregion

    #region Methods
    /// <summary>Заполняет форму существующей целью (режим изменения).</summary>
    public void Load(GoalProgressDto goal)
    {
        _editingId = goal.Id;
        _bindToAccount = goal.AccountId is not null;
        _accountId = goal.AccountId;
        _portfolioId = goal.PortfolioId;

        Name = goal.Name;
        TargetText = NumberInput.ToText(goal.TargetAmount);
        Deadline = goal.Deadline.ToDateTime(TimeOnly.MinValue);
        BindingCaption = $"Привязка: {(goal.AccountId is not null ? "счёт" : "портфель")} «{goal.SourceName}»";

        // Менялись сразу многие свойства (заголовок, видимость блоков): обновляем всё.
        OnPropertyChanged(string.Empty);
    }

    protected override async Task SaveAsync()
    {
        if (!NumberInput.TryParse(TargetText, out var target))
            throw new BusinessRuleException("Целевая сумма должна быть числом, например 150000.");

        if (Deadline is not { } deadline)
            throw new BusinessRuleException("Укажите срок.");

        var date = DateOnly.FromDateTime(deadline);

        if (_editingId is { } id)
        {
            await _goals.UpdateAsync(new UpdateGoalRequest(id, Name, target, date));
            return;
        }

        if (_bindToAccount)
        {
            if (AccountId is not { } accountId)
                throw new BusinessRuleException("Выберите накопительный счёт или вклад.");

            await _goals.CreateAsync(new CreateGoalRequest(Name, target, date, accountId, null));
        }
        else
        {
            if (PortfolioId is not { } portfolioId)
                throw new BusinessRuleException("Выберите портфель.");

            await _goals.CreateAsync(new CreateGoalRequest(Name, target, date, null, portfolioId));
        }
    }

    private void SetBinding(bool toAccount)
    {
        if (_bindToAccount == toAccount)
            return;

        _bindToAccount = toAccount;
        OnPropertyChanged(nameof(IsAccountBinding));
        OnPropertyChanged(nameof(IsPortfolioBinding));
        OnPropertyChanged(nameof(ShowAccountPicker));
        OnPropertyChanged(nameof(ShowPortfolioPicker));
        OnPropertyChanged(nameof(ShowNoAccountsHint));
        OnPropertyChanged(nameof(ShowNoPortfoliosHint));
    }

    private async Task LoadOptionsAsync()
    {
        var accounts = await _accounts.GetBalancesAsync(includeArchived: false);
        AccountOptions = accounts.Where(a => a.Type != AccountType.Debit).ToList();
        PortfolioOptions = await _portfolios.GetSummariesAsync(includeArchived: false);
    } 
    #endregion
}