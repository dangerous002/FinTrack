using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Demo;
using FinTrack.Application.Services;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class MainViewModelTests
{
    [Fact]
    public void Constructor_OpensDashboardAndSelectsFirstItem()
    {
        var viewModel = new MainViewModel(new FakeNavigationService(), CreateDemo());

        Assert.IsType<DashboardViewModel>(viewModel.CurrentPage);
        Assert.True(viewModel.Items[0].IsSelected);
        Assert.All(viewModel.Items.Skip(1), item => Assert.False(item.IsSelected));
        Assert.False(viewModel.SettingsItem.IsSelected);
    }

    [Fact]
    public void NavigateCommand_SelectsOnlyChosenItem()
    {
        var viewModel = new MainViewModel(new FakeNavigationService(), CreateDemo());
        var accounts = viewModel.Items[1];

        viewModel.NavigateCommand.Execute(accounts);

        Assert.IsType<AccountsViewModel>(viewModel.CurrentPage);
        Assert.True(accounts.IsSelected);
        Assert.False(viewModel.Items[0].IsSelected);
    }

    [Fact]
    public void NavigateCommand_Settings_DeselectsMainItems()
    {
        var viewModel = new MainViewModel(new FakeNavigationService(), CreateDemo());

        viewModel.NavigateCommand.Execute(viewModel.SettingsItem);

        Assert.IsType<SettingsViewModel>(viewModel.CurrentPage);
        Assert.True(viewModel.SettingsItem.IsSelected);
        Assert.All(viewModel.Items, item => Assert.False(item.IsSelected));
    }

    [Fact]
    public void NavigateCommand_RaisesCurrentPageChanged()
    {
        var viewModel = new MainViewModel(new FakeNavigationService(), CreateDemo());
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        viewModel.NavigateCommand.Execute(viewModel.Items[2]);

        Assert.Contains(nameof(MainViewModel.CurrentPage), changed);
    }

    private static DemoDataViewModel CreateDemo()
    {
        var factory = new FakeUnitOfWorkFactory();
        var messenger = new StrongReferenceMessenger();
        var seeder = new DemoDataSeeder(
            new AccountService(factory, messenger),
            new CategoryService(factory, messenger),
            new TransactionService(factory, messenger),
            new PortfolioService(factory, messenger),
            new DealService(factory, messenger));
        return new DemoDataViewModel(seeder, new FixedClock());
    }
}