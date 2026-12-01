using System.Windows;
using System.Windows.Controls;

namespace FinTrack.Wpf.Controls;

/// <summary>Показатель: название, крупное значение (уже отформатированная строка) и изменение.</summary>
public partial class KpiTile : UserControl
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(KpiTile), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(string), typeof(KpiTile), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ChangeProperty = DependencyProperty.Register(
        nameof(Change), typeof(decimal?), typeof(KpiTile), new PropertyMetadata(null));

    public static readonly DependencyProperty ChangeTextProperty = DependencyProperty.Register(
        nameof(ChangeText), typeof(string), typeof(KpiTile), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IsGrowthGoodProperty = DependencyProperty.Register(
        nameof(IsGrowthGood), typeof(bool), typeof(KpiTile), new PropertyMetadata(true));

    public KpiTile()
    {
        InitializeComponent();
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public decimal? Change
    {
        get => (decimal?)GetValue(ChangeProperty);
        set => SetValue(ChangeProperty, value);
    }

    public string ChangeText
    {
        get => (string)GetValue(ChangeTextProperty);
        set => SetValue(ChangeTextProperty, value);
    }

    public bool IsGrowthGood
    {
        get => (bool)GetValue(IsGrowthGoodProperty);
        set => SetValue(IsGrowthGoodProperty, value);
    }
}