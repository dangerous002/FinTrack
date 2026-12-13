using CommunityToolkit.Mvvm.Input;
using FinTrack.Wpf.Services;
using System.Windows.Navigation;

namespace FinTrack.Wpf.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;

    public MainViewModel(INavigationService navigation, DemoDataViewModel demo)
    {
        Demo = demo;
        _navigation = navigation;

        Items =
        [
            new NavigationItem("Главная", typeof(DashboardViewModel)),
            new NavigationItem("Счета", typeof(AccountsViewModel)),
            new NavigationItem("Операции", typeof(TransactionsViewModel)),
            new NavigationItem("Категории", typeof(CategoriesViewModel)),
            new NavigationItem("Инвестиции", typeof(InvestmentsViewModel)),
            new NavigationItem("Цели", typeof(GoalsViewModel)),
            new NavigationItem("Аналитика", typeof(AnalyticsViewModel)),
            new NavigationItem("Имущество", typeof(AssetsViewModel))
        ];
        SettingsItem = new NavigationItem("Настройки", typeof(SettingsViewModel));

        NavigateCommand = new RelayCommand<NavigationItem>(item =>
        {
            if (item is not null)
                _navigation.NavigateTo(item.PageType);
        });

        _navigation.Navigated += OnNavigated;
        _navigation.NavigateTo(Items[0].PageType);
    }

    public DemoDataViewModel Demo { get; }

    public IReadOnlyList<NavigationItem> Items { get; }

    public NavigationItem SettingsItem { get; }

    public IRelayCommand<NavigationItem> NavigateCommand { get; }

    public PageViewModelBase? CurrentPage => _navigation.Current;

    private void OnNavigated(object? sender, EventArgs e)
    {
        var currentType = _navigation.Current?.GetType();

        foreach (var item in Items.Append(SettingsItem))
            item.IsSelected = item.PageType == currentType;

        OnPropertyChanged(nameof(CurrentPage));
    }
}