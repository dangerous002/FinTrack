using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.Input;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;
using FinTrack.Wpf.Services;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Продажа имущества: цена, дата и счёт, на который поступят деньги. Перед продажей спрашивает подтверждение.</summary>
public sealed class SellAssetViewModel : EditViewModelBase
{
    #region Fields
    private readonly IAssetService _assets;
    private readonly IAccountService _accounts;
    private readonly IDialogService _dialogs;
    private readonly DateOnly _today;
    private int? _assetId;
    private string _assetName = string.Empty;
    private decimal _cost;
    private string _priceText = string.Empty;
    private DateTime? _date;
    private int? _accountId;
    private IReadOnlyList<AccountBalanceDto> _accountOptions = [];
    #endregion

    #region Constructor
    public SellAssetViewModel(IAssetService assets, IAccountService accounts, IDialogService dialogs, IClock clock)
    {
        _assets = assets;
        _accounts = accounts;
        _dialogs = dialogs;
        _today = clock.Today;
        _date = _today.ToDateTime(TimeOnly.MinValue);

        LoadOptionsCommand = new AsyncRelayCommand(LoadOptionsAsync);
        LoadOptionsCommand.Execute(null);
    }
    #endregion

    #region Commands
    public IAsyncRelayCommand LoadOptionsCommand { get; }
    #endregion

    #region Properties
    public override string Title => "Продажа имущества";
    public string AssetCaption => _assetName;
    public string CostCaption => $"Ваши затраты: {MoneyConverter.FormatMoney(_cost)}";

    [Required(ErrorMessage = "Введите цену продажи.")]
    public string PriceText
    {
        get => _priceText;
        set
        {
            if (SetProperty(ref _priceText, value, true))
                OnPropertyChanged(nameof(ProfitHintText));
        }
    }

    [Required(ErrorMessage = "Укажите дату продажи.")]
    public DateTime? Date
    {
        get => _date;
        set => SetProperty(ref _date, value, true);
    }

    /// <summary>Позже сегодняшнего дня продать нельзя.</summary>
    public DateTime MaxDate => _today.ToDateTime(TimeOnly.MinValue);

    public int? AccountId
    {
        get => _accountId;
        set => SetProperty(ref _accountId, value);
    }

    /// <summary>Дебетовые счета не в архиве: доход можно записать только на них.</summary>
    public IReadOnlyList<AccountBalanceDto> AccountOptions
    {
        get => _accountOptions;
        private set
        {
            if (SetProperty(ref _accountOptions, value))
                OnPropertyChanged(nameof(ShowNoAccountsHint));
        }
    }

    public bool ShowNoAccountsHint => AccountOptions.Count == 0;

    /// <summary>«Результат: +15 000,00 ₽ (+14,3 %)»; пусто, пока цена не введена.</summary>
    public string ProfitHintText
    {
        get
        {
            if (!NumberInput.TryParse(PriceText, out var price) || price <= 0m)
                return string.Empty;

            var probe = new Asset { PurchasePrice = _cost, Status = AssetStatus.Sold, SalePrice = price };
            var profit = AssetCalculator.Profit(probe) ?? 0m;
            var text = AssetCalculator.ProfitPercent(probe) is { } percent
                ? $"{TextFormats.SignedMoney(profit)} ({TextFormats.Percent(percent)})"
                : TextFormats.SignedMoney(profit);

            return $"Результат: {text}";
        }
    }
    #endregion

    #region Methods
    /// <summary>Подставляет в форму продаваемое имущество.</summary>
    public void Load(AssetDto asset)
    {
        _assetId = asset.Id;
        _assetName = asset.Name;
        _cost = asset.Cost;

        OnPropertyChanged(string.Empty);
    }

    protected override async Task<bool> ConfirmAsync()
    {
        // Если данные неполные, не спрашиваем: SaveAsync сразу покажет понятную ошибку.
        if (!TryReadInput(out var price, out _, out var accountId))
            return true;

        var account = AccountOptions.FirstOrDefault(a => a.Id == accountId);
        var where = account is null ? string.Empty : $" Деньги поступят на счёт «{account.Name}».";

        return await _dialogs.ConfirmAsync(
            "Продажа имущества",
            $"Продать «{_assetName}» за {MoneyConverter.FormatMoney(price)}? " +
            $"Имущество станет проданным, изменить или вернуть его будет нельзя.{where}");
    }

    protected override async Task SaveAsync()
    {
        if (!NumberInput.TryParse(PriceText, out var price))
            throw new BusinessRuleException("Цена продажи должна быть числом, например 120000.");

        if (Date is not { } dateTime)
            throw new BusinessRuleException("Укажите дату продажи.");

        var date = DateOnly.FromDateTime(dateTime);
        if (date > _today)
            throw new BusinessRuleException("Дата продажи не может быть в будущем.");

        if (AccountId is not { } accountId)
            throw new BusinessRuleException("Выберите счёт, на который поступят деньги.");

        if (_assetId is not { } assetId)
            throw new InvalidOperationException("Форма продажи открыта без имущества.");

        await _assets.SellAsync(new SellAssetRequest(assetId, price, date, accountId));
    }

    private bool TryReadInput(out decimal price, out DateOnly date, out int accountId)
    {
        date = default;
        accountId = 0;

        if (!NumberInput.TryParse(PriceText, out price) || price <= 0m)
            return false;
        if (Date is not { } dateTime || AccountId is not { } account)
            return false;

        date = DateOnly.FromDateTime(dateTime);
        accountId = account;
        return date <= _today;
    }

    private async Task LoadOptionsAsync()
    {
        var accounts = await _accounts.GetBalancesAsync(includeArchived: false);
        AccountOptions = accounts.Where(a => a.Type == AccountType.Debit).ToList();

        // Чаще всего счёт один: сразу выбираем первый.
        AccountId ??= AccountOptions.FirstOrDefault()?.Id;
    } 
    #endregion
}