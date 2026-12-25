using System.ComponentModel.DataAnnotations;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.Domain.Rules;
using FinTrack.Wpf.Converters;
using CommunityToolkit.Mvvm.Input;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Покупка или продажа позиции (правила 1, 3, 6, 7 проверяет сервис).</summary>
public sealed class DealEditViewModel : EditViewModelBase
{
    #region Fields
    private readonly IDealService _deals;
    private readonly IAccountService _accounts;
    private int? _positionId;
    private string _positionName = string.Empty;
    private InstrumentType _instrumentType = InstrumentType.Stock;
    private decimal _held;
    private DealType _type = DealType.Buy;
    private DateTime? _date;
    private string _quantityText = string.Empty;
    private string _priceText = string.Empty;
    private int? _accountId;
    private IReadOnlyList<AccountBalanceDto> _accountOptions = [];
    #endregion

    #region Constructor
    public DealEditViewModel(IDealService deals, IAccountService accounts, IClock clock)
    {
        _deals = deals;
        _accounts = accounts;
        _date = clock.Today.ToDateTime(TimeOnly.MinValue);

        LoadOptionsCommand = new AsyncRelayCommand(LoadOptionsAsync);
        LoadOptionsCommand.Execute(null);
    }
    #endregion

    #region Commands
    public IAsyncRelayCommand LoadOptionsCommand { get; }
    #endregion

    #region Properties
    public override string Title => $"{(IsBuy ? "Покупка" : "Продажа")}: {PositionName}";

    public string PositionName
    {
        get => _positionName;
        private set => SetProperty(ref _positionName, value);
    }

    /// <summary>«В позиции сейчас: 10». Помогает не продать больше, чем есть (правило 6).</summary>
    public string HeldText => $"В позиции сейчас: {NumberInput.ToText(_held)}";

    /// <summary>Подсказка к полю количества по типу инструмента.</summary>
    public string QuantityHint => InstrumentRules.AllowsFractionalQuantity(_instrumentType)
        ? $"До {InstrumentRules.MaxFractionDigits} знаков после запятой."
        : "Целое количество.";

    public DealType Type
    {
        get => _type;
        private set
        {
            if (!SetProperty(ref _type, value))
                return;

            OnPropertyChanged(nameof(IsBuy));
            OnPropertyChanged(nameof(IsSell));
            OnPropertyChanged(nameof(Title));
        }
    }

    // Переключатель «Покупка / Продажа» привязан к этим свойствам.
    public bool IsBuy
    {
        get => Type == DealType.Buy;
        set { if (value) Type = DealType.Buy; }
    }

    public bool IsSell
    {
        get => Type == DealType.Sell;
        set { if (value) Type = DealType.Sell; }
    }

    [Required(ErrorMessage = "Укажите дату.")]
    public DateTime? Date
    {
        get => _date;
        set => SetProperty(ref _date, value, true);
    }

    [Required(ErrorMessage = "Введите количество.")]
    public string QuantityText
    {
        get => _quantityText;
        set
        {
            if (SetProperty(ref _quantityText, value, true))
                OnPropertyChanged(nameof(TotalText));
        }
    }

    [Required(ErrorMessage = "Введите цену.")]
    public string PriceText
    {
        get => _priceText;
        set
        {
            if (SetProperty(ref _priceText, value, true))
                OnPropertyChanged(nameof(TotalText));
        }
    }

    public int? AccountId
    {
        get => _accountId;
        set => SetProperty(ref _accountId, value);
    }

    /// <summary>Счета расчётов. Правило 3 разрешает сделки по любому типу счёта; архивные не предлагаются.</summary>
    public IReadOnlyList<AccountBalanceDto> AccountOptions
    {
        get => _accountOptions;
        private set => SetProperty(ref _accountOptions, value);
    }

    /// <summary>Сумма сделки: количество × цена; пусто, пока числа введены неверно.</summary>
    public string TotalText
        => NumberInput.TryParse(QuantityText, out var quantity) && NumberInput.TryParse(PriceText, out var price) ? MoneyConverter.FormatMoney(quantity * price) : string.Empty;
    #endregion

    #region Methods
    /// <summary>Подготавливает форму для позиции. Цена по умолчанию равна текущей цене позиции.</summary>
    public void Start(PositionSummary position, DealType type)
    {
        _positionId = position.Id;
        _instrumentType = position.InstrumentType;
        _held = position.Quantity;

        PositionName = position.Name;
        Type = type;
        PriceText = NumberInput.ToText(position.CurrentPrice);

        OnPropertyChanged(nameof(HeldText));
        OnPropertyChanged(nameof(QuantityHint));
        OnPropertyChanged(nameof(Title));
    }

    protected override async Task SaveAsync()
    {
        if (!NumberInput.TryParse(QuantityText, out var quantity))
            throw new BusinessRuleException("Количество должно быть числом, например 10 или 0,5.");

        if (!NumberInput.TryParse(PriceText, out var price))
            throw new BusinessRuleException("Цена должна быть числом, например 250,50.");

        if (Date is not { } date)
            throw new BusinessRuleException("Укажите дату.");

        if (AccountId is not { } accountId)
            throw new BusinessRuleException("Выберите счёт расчётов.");

        var positionId = _positionId ?? throw new InvalidOperationException("Не указана позиция.");

        await _deals.CreateAsync(new CreateDealRequest(
            positionId, accountId, DateOnly.FromDateTime(date), Type, quantity, price));
    }

    private async Task LoadOptionsAsync()
    {
        AccountOptions = await _accounts.GetBalancesAsync(includeArchived: false);
    } 
    #endregion
}