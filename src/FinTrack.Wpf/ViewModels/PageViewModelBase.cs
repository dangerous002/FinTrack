namespace FinTrack.Wpf.ViewModels;

/// <summary>Базовый класс страницы: то, что показывается в правой части главного окна.</summary>
public abstract class PageViewModelBase(string title) : ReloadableViewModel
{
    public string Title { get; } = title;
}