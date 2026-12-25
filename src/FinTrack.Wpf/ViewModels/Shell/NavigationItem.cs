using CommunityToolkit.Mvvm.ComponentModel;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Пункт боковой панели.</summary>
public sealed class NavigationItem(string title, Type pageType) : ObservableObject
{
    private bool _isSelected;

    public string Title { get; } = title;

    public Type PageType { get; } = pageType;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}