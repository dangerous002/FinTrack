using FinTrack.Wpf.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FinTrack.Wpf.Services;

public sealed class NavigationService(IServiceProvider services) : INavigationService
{
    public PageViewModelBase? Current { get; private set; }

    public event EventHandler? Navigated;

    public void NavigateTo(Type pageType)
    {
        if (!typeof(PageViewModelBase).IsAssignableFrom(pageType))
            throw new ArgumentException($"{pageType.Name} не является страницей.", nameof(pageType));

        Current = (PageViewModelBase)services.GetRequiredService(pageType);
        Navigated?.Invoke(this, EventArgs.Empty);
    }
}