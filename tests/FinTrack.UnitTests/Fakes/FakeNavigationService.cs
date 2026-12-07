using System.Runtime.CompilerServices;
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

        // Тестам навигации нужен только объект нужного типа (MainViewModel сравнивает тип страницы).
        // Конструктор страницы не вызываем: у реальных страниц есть зависимости (сервисы, диалоги),
        // и создание через них запускало бы загрузку данных.
        Current = (PageViewModelBase)RuntimeHelpers.GetUninitializedObject(pageType);
        Navigated?.Invoke(this, EventArgs.Empty);
    }
}