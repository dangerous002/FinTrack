using System.ComponentModel.DataAnnotations;
using System.Globalization;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;

namespace FinTrack.Wpf.ViewModels;

public sealed class AccountEditViewModel(IAccountService accounts) : EditViewModelBase
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    private int? _editingId;
    private string _name = string.Empty;
    private AccountType _type = AccountType.Debit;
    private string _initialBalanceText = "0";
    private string _interestRateText = string.Empty;
    private string _termMonthsText = string.Empty;

    public override string Title => IsEditing ? "Изменение счёта" : "Новый счёт";

    public bool IsEditing => _editingId is not null;

    /// <summary>Тип выбирается только при создании: у существующего счёта он не меняется.</summary>
    public bool IsTypeEditable => !IsEditing;

    [Required(ErrorMessage = "Введите название счёта.")]
    [MaxLength(100, ErrorMessage = "Название не длиннее 100 символов.")]
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value, true);
    }

    public AccountType Type
    {
        get => _type;
        set
        {
            if (!SetProperty(ref _type, value))
            {
                return;
            }

            OnPropertyChanged(nameof(IsDebit));
            OnPropertyChanged(nameof(IsSavings));
            OnPropertyChanged(nameof(IsDeposit));

            // Поля вклада скрываются, поэтому их значения очищаются: иначе невидимая ошибка блокировала бы сохранение.
            if (value != AccountType.Deposit)
            {
                InterestRateText = string.Empty;
                TermMonthsText = string.Empty;
            }
        }
    }

    // Три переключателя типа в форме (RadioButton) привязаны к этим свойствам.
    public bool IsDebit
    {
        get => Type == AccountType.Debit;
        set
        {
            if (value)
            {
                Type = AccountType.Debit;
            }
        }
    }

    public bool IsSavings
    {
        get => Type == AccountType.Savings;
        set
        {
            if (value)
            {
                Type = AccountType.Savings;
            }
        }
    }

    public bool IsDeposit
    {
        get => Type == AccountType.Deposit;
        set
        {
            if (value)
            {
                Type = AccountType.Deposit;
            }
        }
    }

    [Required(ErrorMessage = "Введите начальный остаток.")]
    [RegularExpression(@"^-?\d{1,12}([.,]\d{1,2})?$", ErrorMessage = "Введите сумму, например 1500 или 1500,50.")]
    public string InitialBalanceText
    {
        get => _initialBalanceText;
        set => SetProperty(ref _initialBalanceText, value, true);
    }

    [RegularExpression(@"^\d{1,3}([.,]\d{1,2})?$", ErrorMessage = "Введите ставку в процентах, например 16 или 14,5.")]
    public string InterestRateText
    {
        get => _interestRateText;
        set => SetProperty(ref _interestRateText, value, true);
    }

    [RegularExpression(@"^\d{1,3}$", ErrorMessage = "Введите срок в месяцах целым числом.")]
    public string TermMonthsText
    {
        get => _termMonthsText;
        set => SetProperty(ref _termMonthsText, value, true);
    }

    /// <summary>Заполняет форму данными существующего счёта (режим изменения).</summary>
    public void Load(AccountBalanceDto account)
    {
        _editingId = account.Id;

        Name = account.Name;
        Type = account.Type;
        InitialBalanceText = account.InitialBalance.ToString("0.##", Russian);
        InterestRateText = account.InterestRate?.ToString("0.##", Russian) ?? string.Empty;
        TermMonthsText = account.TermMonths?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(IsTypeEditable));
        OnPropertyChanged(nameof(Title));
    }

    protected override async Task SaveAsync()
    {
        var initialBalance = ParseDecimal(InitialBalanceText);
        decimal? rate = IsDeposit && !string.IsNullOrWhiteSpace(InterestRateText)
            ? ParseDecimal(InterestRateText)
            : null;
        int? term = IsDeposit && !string.IsNullOrWhiteSpace(TermMonthsText)
            ? int.Parse(TermMonthsText, CultureInfo.InvariantCulture)
            : null;

        if (_editingId is { } id)
        {
            await accounts.UpdateAsync(new UpdateAccountRequest(id, Name, initialBalance, rate, term));
        }
        else
        {
            await accounts.CreateAsync(new CreateAccountRequest(Name, Type, initialBalance, rate, term));
        }
    }

    // Запятая и точка принимаются одинаково; формат уже проверен регулярным выражением.
    private static decimal ParseDecimal(string text)
        => decimal.Parse(text.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture);
}