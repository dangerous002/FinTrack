using FinTrack.Wpf.ViewModels;

namespace FinTrack.Wpf.Services;

public interface INavigationService
{
    PageViewModelBase? Current { get; }

    event EventHandler? Navigated;

    void NavigateTo(Type pageType);
}

public static class NavigationServiceExtensions
{
    public static void NavigateTo<TPage>(this INavigationService navigation) where TPage : PageViewModelBase
        => navigation.NavigateTo(typeof(TPage));
}