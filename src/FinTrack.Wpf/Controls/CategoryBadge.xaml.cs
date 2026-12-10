using System.Windows;
using System.Windows.Controls;

namespace FinTrack.Wpf.Controls;

public partial class CategoryBadge : UserControl
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(CategoryBadge), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color), typeof(string), typeof(CategoryBadge), new PropertyMetadata("#64748B"));

    public CategoryBadge()
    {
        InitializeComponent();
    }

    /// <summary>Название категории.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Цвет точки в формате #RRGGBB.</summary>
    public string Color
    {
        get => (string)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }
}