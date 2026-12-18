using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class PortfolioEditViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();

    private PortfolioEditViewModel Create() => new(new PortfolioService(_factory, _messenger));

    [Fact]
    public async Task Save_NewPortfolio_CreatesItAndCloses()
    {
        var viewModel = Create();
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;

        viewModel.Name = "Акции";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Акции", Assert.Single(_factory.Data.Portfolios).Name);
        Assert.True(closed);
        Assert.Equal("Новый портфель", viewModel.Title);
    }

    [Fact]
    public async Task Save_EmptyName_DoesNotSaveAndStaysOpen()
    {
        var viewModel = Create();
        bool? closed = null;
        viewModel.CloseRequested += (_, saved) => closed = saved;

        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasErrors);
        Assert.Empty(_factory.Data.Portfolios);
        Assert.Null(closed);
    }

    [Fact]
    public async Task Save_ExistingPortfolio_ChangesName()
    {
        _factory.Data.Portfolios.Add(new Portfolio { Id = 1, Name = "Акции" });
        var viewModel = Create();

        viewModel.Load(new PortfolioSummary(1, "Акции", 0m, 0m, 0m, null, false, []));
        viewModel.Name = "Российские акции";
        await viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal("Российские акции", Assert.Single(_factory.Data.Portfolios).Name);
        Assert.Equal("Изменение портфеля", viewModel.Title);
    }
}