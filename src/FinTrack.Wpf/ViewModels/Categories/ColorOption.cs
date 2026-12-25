using CommunityToolkit.Mvvm.ComponentModel;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Цвет в палитре выбора цвета категории.</summary>
public sealed class ColorOption(string value) : ObservableObject
{
    private bool _isSelected;

    /// <summary>Цвет в формате #RRGGBB.</summary>
    public string Value { get; } = value;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}