using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class AssetsViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 20);
    private static readonly DateOnly SaleDate = new(2026, 11, 10);

    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly FakeDialogService _dialogs = new();

    public AssetsViewModelTests()
    {
        _factory.Data.Accounts.Add(new Account { Id = 1, Name = "Карта", Type = AccountType.Debit });
    }

    private AssetsViewModel Create()
        => new(new AssetService(_factory, _messenger), _dialogs, new FixedClock(Today), _messenger);

    private async Task<AssetsViewModel> LoadedAsync()
    {
        var viewModel = Create();
        await viewModel.LoadCommand.ExecuteAsync(null);
        return viewModel;
    }

    private void AddAsset(
        int id,
        string name,
        AssetStatus status = AssetStatus.InStock,
        AssetGroup group = AssetGroup.Electronics,
        decimal purchase = 100_000m,
        decimal extra = 5_000m)
        => _factory.Data.Assets.Add(new Asset
        {
            Id = id,
            Name = name,
            Group = group,
            PurchasePrice = purchase,
            ExtraCosts = extra,
            Status = status
        });

    private void AddSold(int id, string name, decimal salePrice)
        => _factory.Data.Assets.Add(new Asset
        {
            Id = id,
            Name = name,
            Group = AssetGroup.Electronics,
            PurchasePrice = 100_000m,
            ExtraCosts = 5_000m,
            Status = AssetStatus.Sold,
            SalePrice = salePrice,
            SaleDate = SaleDate,
            SaleAccountId = 1
        });

    // ---------- Список ----------

    [Fact]
    public async Task Load_ShowsActiveByNameThenSold_AndFillsTexts()
    {
        AddAsset(1, "Ноутбук");
        AddSold(2, "Планшет", 120_000m);

        var viewModel = await LoadedAsync();

        Assert.Equal(["Ноутбук", "Планшет"], viewModel.Items.Select(i => i.Name).ToArray());

        var laptop = viewModel.Items[0];
        Assert.Equal("Электроника", laptop.GroupText);
        Assert.Equal("На складе", laptop.StatusText);
        Assert.Equal(MoneyConverter.FormatMoney(105_000m), laptop.CostText);
        Assert.Equal(
            $"Закупка {MoneyConverter.FormatMoney(100_000m)} + расходы {MoneyConverter.FormatMoney(5_000m)}",
            laptop.PurchaseText);
        Assert.True(laptop.CanChange);
        Assert.Equal("В продажу", laptop.ToggleText);
        Assert.Equal(string.Empty, laptop.SaleText);
        Assert.Equal(string.Empty, laptop.ProfitText);
    }

    [Fact]
    public async Task Load_NoExtraCosts_PurchaseTextHasNoExpensesPart()
    {
        AddAsset(1, "Ноутбук", extra: 0m);

        var item = (await LoadedAsync()).Items.Single();

        Assert.Equal($"Закупка {MoneyConverter.FormatMoney(100_000m)}", item.PurchaseText);
    }

    [Fact]
    public async Task Load_ForSaleAsset_OffersReturnToStock()
    {
        AddAsset(1, "Ноутбук", AssetStatus.ForSale);

        var item = (await LoadedAsync()).Items.Single();

        Assert.True(item.IsForSale);
        Assert.Equal("В продаже", item.StatusText);
        Assert.Equal("Вернуть на склад", item.ToggleText);
    }

    [Fact]
    public async Task Load_SoldAsset_ShowsSaleAndProfitAndLocksActions()
    {
        AddSold(1, "Планшет", 120_000m);

        var item = (await LoadedAsync()).Items.Single();

        Assert.True(item.IsSold);
        Assert.False(item.CanChange);
        Assert.Equal(
            $"Продано {TextFormats.ShortDate(SaleDate, Today)} за {MoneyConverter.FormatMoney(120_000m)} · счёт «Карта»",
            item.SaleText);
        Assert.Equal(
            $"{TextFormats.SignedMoney(15_000m)} ({TextFormats.Percent(14.3m)})",
            item.ProfitText);
        Assert.True(item.IsProfit);
        Assert.False(item.IsLoss);
    }

    [Fact]
    public async Task Load_SoldBelowCost_IsLoss()
    {
        AddSold(1, "Планшет", 90_000m);

        var item = (await LoadedAsync()).Items.Single();

        Assert.True(item.IsLoss);
        Assert.False(item.IsProfit);
    }

    [Fact]
    public async Task Load_Summary_ShowsValueCountAndProfit()
    {
        AddAsset(1, "Ноутбук");                                                        // 105 000
        AddAsset(2, "Машина", AssetStatus.ForSale, AssetGroup.Car, 50_000m, 0m);       // 50 000
        AddSold(3, "Планшет", 120_000m);                                               // прибыль 15 000

        var viewModel = await LoadedAsync();

        Assert.Equal(MoneyConverter.FormatMoney(155_000m), viewModel.ValueText);
        Assert.Equal("2", viewModel.ActiveCountText);
        Assert.Equal(TextFormats.SignedMoney(15_000m), viewModel.SoldProfitText);
    }

    [Fact]
    public async Task Load_NoAssets_IsEmptyWithHint()
    {
        var viewModel = await LoadedAsync();

        Assert.True(viewModel.IsEmpty);
        Assert.Contains("пока нет", viewModel.EmptyText);
        Assert.Equal(MoneyConverter.FormatMoney(0m), viewModel.ValueText);
        Assert.Equal("0", viewModel.ActiveCountText);
    }

    // ---------- Фильтры ----------

    [Fact]
    public async Task GroupFilter_NarrowsList()
    {
        AddAsset(1, "Ноутбук");
        AddAsset(2, "Машина", group: AssetGroup.Car);
        var viewModel = await LoadedAsync();

        viewModel.SelectedGroupFilter = viewModel.GroupFilters.Single(f => f.Value == AssetGroup.Car);

        Assert.Equal("Машина", viewModel.Items.Single().Name);
    }

    [Fact]
    public async Task StatusFilter_NarrowsList()
    {
        AddAsset(1, "Ноутбук");
        AddAsset(2, "Планшет", AssetStatus.ForSale);
        var viewModel = await LoadedAsync();

        viewModel.SelectedStatusFilter = viewModel.StatusFilters.Single(f => f.Value == AssetStatus.ForSale);

        Assert.Equal("Планшет", viewModel.Items.Single().Name);
    }

    [Fact]
    public async Task Filters_AreCombined()
    {
        AddAsset(1, "Ноутбук", AssetStatus.ForSale);
        AddAsset(2, "Машина", AssetStatus.ForSale, AssetGroup.Car);
        AddAsset(3, "Гараж", AssetStatus.InStock, AssetGroup.Car);
        var viewModel = await LoadedAsync();

        viewModel.SelectedGroupFilter = viewModel.GroupFilters.Single(f => f.Value == AssetGroup.Car);
        viewModel.SelectedStatusFilter = viewModel.StatusFilters.Single(f => f.Value == AssetStatus.ForSale);

        Assert.Equal("Машина", viewModel.Items.Single().Name);
    }

    [Fact]
    public async Task Filter_WithoutMatches_ShowsNothingFoundHint()
    {
        AddAsset(1, "Ноутбук");
        var viewModel = await LoadedAsync();

        viewModel.SelectedGroupFilter = viewModel.GroupFilters.Single(f => f.Value == AssetGroup.RealEstate);

        Assert.True(viewModel.IsEmpty);
        Assert.Contains("Ничего не найдено", viewModel.EmptyText);
    }

    [Fact]
    public async Task Filter_AllOption_ShowsEverythingAgain()
    {
        AddAsset(1, "Ноутбук");
        AddAsset(2, "Машина", group: AssetGroup.Car);
        var viewModel = await LoadedAsync();
        viewModel.SelectedGroupFilter = viewModel.GroupFilters.Single(f => f.Value == AssetGroup.Car);

        viewModel.SelectedGroupFilter = viewModel.GroupFilters[0];

        Assert.Equal(2, viewModel.Items.Count);
    }

    [Fact]
    public async Task Filters_DoNotChangeSummary()
    {
        AddAsset(1, "Ноутбук");
        AddAsset(2, "Машина", group: AssetGroup.Car, purchase: 50_000m, extra: 0m);
        var viewModel = await LoadedAsync();

        viewModel.SelectedGroupFilter = viewModel.GroupFilters.Single(f => f.Value == AssetGroup.Car);

        Assert.Equal(MoneyConverter.FormatMoney(155_000m), viewModel.ValueText);
    }

    [Fact]
    public async Task Filter_SurvivesReload()
    {
        AddAsset(1, "Ноутбук");
        AddAsset(2, "Машина", group: AssetGroup.Car);
        var viewModel = await LoadedAsync();
        viewModel.SelectedGroupFilter = viewModel.GroupFilters.Single(f => f.Value == AssetGroup.Car);

        await new AssetService(_factory, _messenger).CreateAsync(
            new CreateAssetRequest("Телефон", AssetGroup.Electronics, 1_000m, 0m));

        Assert.Equal("Машина", viewModel.Items.Single().Name);
    }

    // ---------- Действия ----------

    [Fact]
    public async Task ToggleForSale_MovesBetweenInStockAndForSale()
    {
        AddAsset(1, "Ноутбук");
        var viewModel = await LoadedAsync();

        await viewModel.ToggleForSaleCommand.ExecuteAsync(viewModel.Items.Single());
        Assert.Equal(AssetStatus.ForSale, _factory.Data.Assets.Single().Status);
        Assert.Equal("В продаже", viewModel.Items.Single().StatusText);

        await viewModel.ToggleForSaleCommand.ExecuteAsync(viewModel.Items.Single());
        Assert.Equal(AssetStatus.InStock, _factory.Data.Assets.Single().Status);
    }

    [Fact]
    public async Task ToggleForSale_Sold_ShowsErrorAndKeepsStatus()
    {
        AddSold(1, "Планшет", 120_000m);
        var viewModel = await LoadedAsync();

        await viewModel.ToggleForSaleCommand.ExecuteAsync(viewModel.Items.Single());

        Assert.Single(_dialogs.Errors);
        Assert.Equal(AssetStatus.Sold, _factory.Data.Assets.Single().Status);
    }

    [Fact]
    public async Task Delete_Confirmed_RemovesAsset()
    {
        AddAsset(1, "Ноутбук");
        var viewModel = await LoadedAsync();
        _dialogs.ConfirmResult = true;

        await viewModel.DeleteCommand.ExecuteAsync(viewModel.Items.Single());

        Assert.Empty(_factory.Data.Assets);
        Assert.True(viewModel.IsEmpty);
        Assert.Contains("Ноутбук", Assert.Single(_dialogs.ConfirmMessages));
    }

    [Fact]
    public async Task Delete_NotConfirmed_KeepsAsset()
    {
        AddAsset(1, "Ноутбук");
        var viewModel = await LoadedAsync();
        _dialogs.ConfirmResult = false;

        await viewModel.DeleteCommand.ExecuteAsync(viewModel.Items.Single());

        Assert.Single(_factory.Data.Assets);
    }

    [Fact]
    public async Task AssetsChanged_ReloadsList()
    {
        var viewModel = await LoadedAsync();
        Assert.True(viewModel.IsEmpty);

        await new AssetService(_factory, _messenger).CreateAsync(
            new CreateAssetRequest("Ноутбук", AssetGroup.Electronics, 100_000m, 0m));

        Assert.Single(viewModel.Items);
    }


    [Fact]
    public async Task AddCommand_OpensAssetForm()
    {
        var viewModel = Create();

        await viewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal(typeof(AssetEditViewModel), Assert.Single(_dialogs.ShownDialogs));
    }

    [Fact]
    public async Task EditCommand_OpensAssetForm()
    {
        AddAsset(1, "Ноутбук");
        var viewModel = await LoadedAsync();

        await viewModel.EditCommand.ExecuteAsync(viewModel.Items.Single());

        Assert.Equal(typeof(AssetEditViewModel), Assert.Single(_dialogs.ShownDialogs));
    }

    [Fact]
    public async Task SellCommand_OpensSaleForm()
    {
        AddAsset(1, "Ноутбук");
        var viewModel = await LoadedAsync();

        await viewModel.SellCommand.ExecuteAsync(viewModel.Items.Single());

        Assert.Equal(typeof(SellAssetViewModel), Assert.Single(_dialogs.ShownDialogs));
    }
}