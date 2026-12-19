using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Demo;
using FinTrack.Application.Services;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class DemoDataViewModelTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly DemoDataViewModel _viewModel;

    public DemoDataViewModelTests()
    {
        var messenger = new StrongReferenceMessenger();
        var seeder = new DemoDataSeeder(
            new AccountService(_factory, messenger),
            new CategoryService(_factory, messenger),
            new TransactionService(_factory, messenger),
            new PortfolioService(_factory, messenger),
            new DealService(_factory, messenger));
        _viewModel = new DemoDataViewModel(seeder, new FixedClock());
    }

    [Fact]
    public void StatusText_Initially_IsEmpty()
    {
        Assert.Equal(string.Empty, _viewModel.StatusText);
    }

    [Fact]
    public async Task SeedCommand_EmptyDatabase_ReportsCreatedCount()
    {
        await _viewModel.SeedCommand.ExecuteAsync(null);

        Assert.Equal(
            $"Добавлено операций: {_factory.Data.Transactions.Count}.",
            _viewModel.StatusText);
        Assert.NotEmpty(_factory.Data.Transactions);
    }

    [Fact]
    public async Task SeedCommand_SecondRun_ReportsThatDatabaseIsNotEmpty()
    {
        await _viewModel.SeedCommand.ExecuteAsync(null);
        var count = _factory.Data.Transactions.Count;

        await _viewModel.SeedCommand.ExecuteAsync(null);

        Assert.Contains("уже есть счета", _viewModel.StatusText);
        Assert.Equal(count, _factory.Data.Transactions.Count);
    }
}