using System.Windows;
using System.Windows.Controls;

namespace FinTrack.Wpf.Controls;

/// <summary>
/// Изменение показателя: ▲ / ▼ и текст. Рост окрашивается в цвет дохода, падение в цвет расхода;
/// если рост — это плохо (например, расходы), укажите IsGrowthGood="False".
/// </summary>
public partial class TrendIndicator : UserControl
{
    public static readonly DependencyProperty ChangeProperty = DependencyProperty.Register(
        nameof(Change), typeof(decimal?), typeof(TrendIndicator),
        new PropertyMetadata(null, OnAppearanceChanged));

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(TrendIndicator),
        new PropertyMetadata(string.Empty, OnAppearanceChanged));

    public static readonly DependencyProperty IsGrowthGoodProperty = DependencyProperty.Register(
        nameof(IsGrowthGood), typeof(bool), typeof(TrendIndicator),
        new PropertyMetadata(true, OnAppearanceChanged));

    public TrendIndicator()
    {
        InitializeComponent();
        Update();
    }

    /// <summary>Знак изменения. Если null, индикатор скрыт.</summary>
    public decimal? Change
    {
        get => (decimal?)GetValue(ChangeProperty);
        set => SetValue(ChangeProperty, value);
    }

    /// <summary>Подпись, например «+2,4 % за месяц».</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public bool IsGrowthGood
    {
        get => (bool)GetValue(IsGrowthGoodProperty);
        set => SetValue(IsGrowthGoodProperty, value);
    }

    private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((TrendIndicator)d).Update();

    private void Update()
    {
        if (Change is not { } change)
        {
            Visibility = Visibility.Collapsed;
            return;
        }

        Visibility = Visibility.Visible;
        ArrowText.Text = change > 0 ? "▲" : change < 0 ? "▼" : "–";
        ValueText.Text = Text;

        var brushKey = change == 0
                        ? "TextMutedBrush"
                        : (change > 0) == IsGrowthGood ? "IncomeBrush" : "ExpenseBrush";

        // SetResourceReference сохраняет переключение темы на лету
        ArrowText.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
        ValueText.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
    }
}