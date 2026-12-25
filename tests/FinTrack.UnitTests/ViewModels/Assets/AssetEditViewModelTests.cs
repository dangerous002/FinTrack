using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class AssetEditViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();

    private AssetEditViewModel Create() => new(new AssetService(_factory, _messenger));

    [Fact]
    public void New_HasCreateTitleAndDefaultGroup()
    {
        var viewModel = Create();

        Assert.Equal("Новое имущество", viewModel.Title);
        Assert.False(viewModel.IsEditing);
        Assert.Equal(AssetGroup.Electronics, viewModel.Group);
        Assert.Equal(4, viewModel.GroupOptions.Count);
    }

    [Fact]
    public async Task Save_CreatesAssetInStockAndCloses()
    {
        var viewModel = Create();
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;

        viewModel.Name = "Ноутбук";
        viewModel.Group = AssetGroup.Electronics;
        viewModel.PurchaseText = "100 000";
        viewModel.ExtraCostsText = "5000";
        await viewModel.SaveCommand.ExecuteAsync(null);

        var asset = Assert.Single(_factory.Data.Assets);
        Assert.Equal("Ноутбук", asset.Name);
        Assert.Equal(100_000m, asset.PurchasePrice);
        Assert.Equal(5_000m, asset.ExtraCosts);
        Assert.Equal(AssetStatus.InStock, asset.Status);
        Assert.True(closed);
    }

    [Fact]
    public async Task Save_EmptyExtraCosts_MeansZero()
    {
        var viewModel = Create();

        viewModel.Name = "Ноутбук";
        viewModel.PurchaseText = "100000";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(0m, _factory.Data.Assets.Single().ExtraCosts);
    }

    [Fact]
    public async Task Save_PriceIsNotANumber_ShowsError()
    {
        var viewModel = Create();

        viewModel.Name = "Ноутбук";
        viewModel.PurchaseText = "abc";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.ErrorMessage);
        Assert.Empty(_factory.Data.Assets);
    }

    [Fact]
    public async Task Save_ExtraCostsIsNotANumber_ShowsError()
    {
        var viewModel = Create();

        viewModel.Name = "Ноутбук";
        viewModel.PurchaseText = "100000";
        viewModel.ExtraCostsText = "много";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.ErrorMessage);
        Assert.Empty(_factory.Data.Assets);
    }

    [Fact]
    public async Task Save_EmptyName_HasValidationErrorsAndSavesNothing()
    {
        var viewModel = Create();

        viewModel.PurchaseText = "100000";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasErrors);
        Assert.Empty(_factory.Data.Assets);
    }

    [Fact]
    public async Task Save_ZeroPrice_ShowsBusinessRuleError()
    {
        var viewModel = Create();

        viewModel.Name = "Ноутбук";
        viewModel.PurchaseText = "0";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Закупочная цена должна быть больше нуля.", viewModel.ErrorMessage);
        Assert.Empty(_factory.Data.Assets);
    }

    [Fact]
    public void Load_FillsFormInEditMode()
    {
        var viewModel = Create();

        viewModel.Load(Dto(7));

        Assert.True(viewModel.IsEditing);
        Assert.Equal("Изменение имущества", viewModel.Title);
        Assert.Equal("Машина", viewModel.Name);
        Assert.Equal(AssetGroup.Car, viewModel.Group);
        Assert.Equal("900000", viewModel.PurchaseText);
        Assert.Equal("30000", viewModel.ExtraCostsText);
    }

    [Fact]
    public void Load_ZeroExtraCosts_LeavesFieldEmpty()
    {
        var viewModel = Create();

        viewModel.Load(Dto(7, extra: 0m));

        Assert.Equal(string.Empty, viewModel.ExtraCostsText);
    }

    [Fact]
    public async Task Save_Editing_UpdatesAssetAndKeepsStatus()
    {
        _factory.Data.Assets.Add(new Asset
        {
            Id = 7,
            Name = "Машина",
            Group = AssetGroup.Car,
            PurchasePrice = 900_000m,
            ExtraCosts = 30_000m,
            Status = AssetStatus.ForSale
        });
        var viewModel = Create();
        viewModel.Load(Dto(7));

        viewModel.Name = "Машина (седан)";
        viewModel.PurchaseText = "950000";
        await viewModel.SaveCommand.ExecuteAsync(null);

        var asset = _factory.Data.Assets.Single();
        Assert.Equal("Машина (седан)", asset.Name);
        Assert.Equal(950_000m, asset.PurchasePrice);
        Assert.Equal(AssetStatus.ForSale, asset.Status);
    }

    private static AssetDto Dto(int id, decimal extra = 30_000m)
        => new(id, "Машина", AssetGroup.Car, 900_000m, extra, 900_000m + extra,
            AssetStatus.ForSale, null, null, null, null, null, null);
}