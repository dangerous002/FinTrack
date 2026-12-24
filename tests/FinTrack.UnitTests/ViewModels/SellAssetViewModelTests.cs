using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class SellAssetViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly FakeDialogService _dialogs = new();

    public SellAssetViewModelTests()
    {
        _factory.Data.Accounts.AddRange(
        [
            new Account { Id = 1, Name = "Карта", Type = AccountType.Debit },
            new Account { Id = 2, Name = "Накопительный", Type = AccountType.Savings },
            new Account { Id = 3, Name = "Старый", Type = AccountType.Debit, IsArchived = true }
        ]);
        _factory.Data.Assets.Add(new Asset
        {
            Id = 1,
            Name = "Ноутбук",
            Group = AssetGroup.Electronics,
            PurchasePrice = 100_000m,
            ExtraCosts = 5_000m,
            Status = AssetStatus.InStock
        });
    }

    private async Task<SellAssetViewModel> CreateAsync()
    {
        var viewModel = new SellAssetViewModel(
            new AssetService(_factory, _messenger),
            new AccountService(_factory, _messenger),
            _dialogs,
            new FixedClock(Today));

        await viewModel.LoadOptionsCommand.ExecuteAsync(null);
        viewModel.Load(new AssetDto(
            1, "Ноутбук", AssetGroup.Electronics, 100_000m, 5_000m, 105_000m,
            AssetStatus.InStock, null, null, null, null, null, null));
        return viewModel;
    }

    [Fact]
    public async Task Options_AreActiveDebitAccounts_AndFirstIsSelected()
    {
        var viewModel = await CreateAsync();

        Assert.Equal([1], viewModel.AccountOptions.Select(a => a.Id).ToArray());
        Assert.Equal(1, viewModel.AccountId);
        Assert.False(viewModel.ShowNoAccountsHint);
    }

    [Fact]
    public async Task Defaults_DateIsTodayAndCannotBeLater()
    {
        var viewModel = await CreateAsync();

        Assert.Equal(Today.ToDateTime(TimeOnly.MinValue), viewModel.Date);
        Assert.Equal(Today.ToDateTime(TimeOnly.MinValue), viewModel.MaxDate);
        Assert.Equal("Ноутбук", viewModel.AssetCaption);
        Assert.Equal($"Ваши затраты: {MoneyConverter.FormatMoney(105_000m)}", viewModel.CostCaption);
    }

    [Fact]
    public async Task ProfitHint_ShowsResultOfEnteredPrice()
    {
        var viewModel = await CreateAsync();
        Assert.Equal(string.Empty, viewModel.ProfitHintText);

        viewModel.PriceText = "120000";
        Assert.Equal(
            $"Результат: {TextFormats.SignedMoney(15_000m)} ({TextFormats.Percent(14.3m)})",
            viewModel.ProfitHintText);

        viewModel.PriceText = "90000";
        Assert.StartsWith("Результат: \u2212", viewModel.ProfitHintText);

        viewModel.PriceText = "abc";
        Assert.Equal(string.Empty, viewModel.ProfitHintText);
    }

    [Fact]
    public async Task Save_Confirmed_SellsAssetAndCloses()
    {
        var viewModel = await CreateAsync();
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;
        _dialogs.ConfirmResult = true;

        viewModel.PriceText = "120 000";
        await viewModel.SaveCommand.ExecuteAsync(null);

        var asset = _factory.Data.Assets.Single();
        Assert.Equal(AssetStatus.Sold, asset.Status);
        Assert.Equal(120_000m, asset.SalePrice);
        Assert.Equal(Today, asset.SaleDate);
        Assert.Equal(1, asset.SaleAccountId);

        var income = Assert.Single(_factory.Data.Transactions);
        Assert.Equal(TransactionType.Income, income.Type);
        Assert.Equal(120_000m, income.Amount);
        Assert.True(closed);
    }

    [Fact]
    public async Task Save_AsksConfirmationWithAssetPriceAndAccount()
    {
        var viewModel = await CreateAsync();

        viewModel.PriceText = "120000";
        await viewModel.SaveCommand.ExecuteAsync(null);

        var message = Assert.Single(_dialogs.ConfirmMessages);
        Assert.Contains("Ноутбук", message);
        Assert.Contains(MoneyConverter.FormatMoney(120_000m), message);
        Assert.Contains("Карта", message);
    }

    [Fact]
    public async Task Save_NotConfirmed_KeepsFormOpenAndSellsNothing()
    {
        var viewModel = await CreateAsync();
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;
        _dialogs.ConfirmResult = false;

        viewModel.PriceText = "120000";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Null(closed);
        Assert.Equal(AssetStatus.InStock, _factory.Data.Assets.Single().Status);
        Assert.Empty(_factory.Data.Transactions);
    }

    [Fact]
    public async Task Save_EmptyPrice_HasValidationErrorsAndDoesNotAsk()
    {
        var viewModel = await CreateAsync();

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasErrors);
        Assert.Empty(_dialogs.ConfirmMessages);
        Assert.Empty(_factory.Data.Transactions);
    }

    [Fact]
    public async Task Save_PriceIsNotANumber_ShowsErrorWithoutAsking()
    {
        var viewModel = await CreateAsync();

        viewModel.PriceText = "abc";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.ErrorMessage);
        Assert.Empty(_dialogs.ConfirmMessages);
    }

    [Fact]
    public async Task Save_FutureDate_ShowsErrorWithoutAsking()
    {
        var viewModel = await CreateAsync();

        viewModel.PriceText = "120000";
        viewModel.Date = Today.AddDays(1).ToDateTime(TimeOnly.MinValue);
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Дата продажи не может быть в будущем.", viewModel.ErrorMessage);
        Assert.Empty(_dialogs.ConfirmMessages);
        Assert.Equal(AssetStatus.InStock, _factory.Data.Assets.Single().Status);
    }

    [Fact]
    public async Task Save_NoAccountSelected_ShowsError()
    {
        var viewModel = await CreateAsync();

        viewModel.PriceText = "120000";
        viewModel.AccountId = null;
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Выберите счёт, на который поступят деньги.", viewModel.ErrorMessage);
        Assert.Empty(_factory.Data.Transactions);
    }

    [Fact]
    public async Task NoDebitAccounts_ShowsHint()
    {
        _factory.Data.Accounts.RemoveAll(a => a.Type == AccountType.Debit);

        var viewModel = await CreateAsync();

        Assert.True(viewModel.ShowNoAccountsHint);
        Assert.Null(viewModel.AccountId);
    }
}