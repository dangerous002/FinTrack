using FinTrack.Wpf.Services;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.Fakes;

public sealed class FakeNavigationService : INavigationService
{
    public PageViewModelBase? Current { get; private set; }

    public event EventHandler? Navigated;

    public List<Type> History { get; } = [];

    public void NavigateTo(Type pageType)
    {
        History.Add(pageType);
        Current = (PageViewModelBase)Activator.CreateInstance(pageType)!;
        Navigated?.Invoke(this, EventArgs.Empty);
    }
}