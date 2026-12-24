using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;
using FinTrack.Wpf.ViewModels.Dashboard;

namespace FinTrack.UnitTests.ViewModels.Dashboard;

public class AssetsWidgetViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();

    private async Task<AssetsWidgetViewModel> CreateWidgetAsync()
    {
        var widget = new AssetsWidgetViewModel(new AssetService(_factory, _messenger), _messenger);
        await Settle(widget);
        return widget;
    }

    private static Task Settle(AssetsWidgetViewModel widget)
        => widget.LoadCommand.ExecutionTask ?? Task.CompletedTask;

    private void AddAsset(int id, AssetStatus status, decimal purchase, decimal extra = 0m)
        => _factory.Data.Assets.Add(new Asset
        {
            Id = id,
            Name = $"Вещь {id}",
            Group = AssetGroup.Other,
            PurchasePrice = purchase,
            ExtraCosts = extra,
            Status = status
        });

    private void AddSold(int id, decimal purchase, decimal salePrice)
        => _factory.Data.Assets.Add(new Asset
        {
            Id = id,
            Name = $"Вещь {id}",
            Group = AssetGroup.Other,
            PurchasePrice = purchase,
            Status = AssetStatus.Sold,
            SalePrice = salePrice,
            SaleDate = new DateOnly(2026, 11, 10)
        });

    [Fact]
    public async Task Load_ShowsValueCountAndProfit()
    {
        AddAsset(1, AssetStatus.InStock, 100_000m, 5_000m);   // 105 000
        AddAsset(2, AssetStatus.ForSale, 50_000m);            // 50 000
        AddSold(3, 100_000m, 120_000m);                       // прибыль 20 000

        var widget = await CreateWidgetAsync();

        Assert.True(widget.HasData);
        Assert.Equal(MoneyConverter.FormatMoney(155_000m), widget.ValueText);
        Assert.Equal("Не продано: 2", widget.CountText);
        Assert.Equal($"Прибыль от продаж: {TextFormats.SignedMoney(20_000m)}", widget.ProfitText);
        Assert.True(widget.IsProfit);
        Assert.False(widget.IsLoss);
    }

    [Fact]
    public async Task Load_SoldWithLoss_MarksLoss()
    {
        AddSold(1, 100_000m, 80_000m);

        var widget = await CreateWidgetAsync();

        Assert.True(widget.IsLoss);
        Assert.False(widget.IsProfit);
        Assert.Equal($"Прибыль от продаж: {TextFormats.SignedMoney(-20_000m)}", widget.ProfitText);
    }

    [Fact]
    public async Task Load_EverythingSold_StillHasData()
    {
        AddSold(1, 100_000m, 120_000m);

        var widget = await CreateWidgetAsync();

        Assert.True(widget.HasData);
        Assert.Equal(MoneyConverter.FormatMoney(0m), widget.ValueText);
        Assert.Equal("Не продано: 0", widget.CountText);
    }

    [Fact]
    public async Task Load_NoAssets_HasNoData()
    {
        var widget = await CreateWidgetAsync();

        Assert.False(widget.HasData);
        Assert.Equal(string.Empty, widget.ProfitText);
        Assert.False(widget.IsProfit);
        Assert.False(widget.IsLoss);
    }

    [Fact]
    public async Task AssetsChanged_Reloads()
    {
        var widget = await CreateWidgetAsync();
        Assert.False(widget.HasData);

        await new AssetService(_factory, _messenger).CreateAsync(
            new CreateAssetRequest("Ноутбук", AssetGroup.Electronics, 100_000m, 0m));
        await Settle(widget);

        Assert.True(widget.HasData);
        Assert.Equal(MoneyConverter.FormatMoney(100_000m), widget.ValueText);
    }
}