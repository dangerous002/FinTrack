using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class MainViewModelTests
{
    [Fact]
    public void Constructor_OpensDashboardAndSelectsFirstItem()
    {
        var viewModel = new MainViewModel(new FakeNavigationService());

        Assert.IsType<DashboardViewModel>(viewModel.CurrentPage);
        Assert.True(viewModel.Items[0].IsSelected);
        Assert.All(viewModel.Items.Skip(1), item => Assert.False(item.IsSelected));
        Assert.False(viewModel.SettingsItem.IsSelected);
    }

    [Fact]
    public void NavigateCommand_SelectsOnlyChosenItem()
    {
        var viewModel = new MainViewModel(new FakeNavigationService());
        var accounts = viewModel.Items[1];

        viewModel.NavigateCommand.Execute(accounts);

        Assert.IsType<AccountsViewModel>(viewModel.CurrentPage);
        Assert.True(accounts.IsSelected);
        Assert.False(viewModel.Items[0].IsSelected);
    }

    [Fact]
    public void NavigateCommand_Settings_DeselectsMainItems()
    {
        var viewModel = new MainViewModel(new FakeNavigationService());

        viewModel.NavigateCommand.Execute(viewModel.SettingsItem);

        Assert.IsType<SettingsViewModel>(viewModel.CurrentPage);
        Assert.True(viewModel.SettingsItem.IsSelected);
        Assert.All(viewModel.Items, item => Assert.False(item.IsSelected));
    }

    [Fact]
    public void NavigateCommand_RaisesCurrentPageChanged()
    {
        var viewModel = new MainViewModel(new FakeNavigationService());
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        viewModel.NavigateCommand.Execute(viewModel.Items[2]);

        Assert.Contains(nameof(MainViewModel.CurrentPage), changed);
    }
}