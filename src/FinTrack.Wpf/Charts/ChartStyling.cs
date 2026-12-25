using System.Windows;
using System.Windows.Controls;
using LiveChartsCore.SkiaSharpView.WPF;

namespace FinTrack.Wpf.Charts;

/// <summary>
/// Присоединяемое свойство <c>charts:ChartStyling.Themed="True"</c>: красит саму диаграмму под тему
/// (фон, легенда, подсказка). Цвета серий и осей задаёт <see cref="ChartFactory"/>.
/// </summary>
public static class ChartStyling
{
    public static readonly DependencyProperty ThemedProperty = DependencyProperty.RegisterAttached(
        "Themed", typeof(bool), typeof(ChartStyling), new PropertyMetadata(false, OnThemedChanged));

    public static bool GetThemed(DependencyObject element) => (bool)element.GetValue(ThemedProperty);

    public static void SetThemed(DependencyObject element, bool value) => element.SetValue(ThemedProperty, value);

    private static void OnThemedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not true)
            return;

        // Фон диаграммы — та же кисть, что у карточки, и она следует за темой.
        if (d is Control control)
            control.SetResourceReference(Control.BackgroundProperty, "SurfaceBrush");

        switch (d)
        {
            case CartesianChart cartesian:
                cartesian.LegendTextPaint = ChartTheme.CreateLegendTextPaint();
                cartesian.TooltipTextPaint = ChartTheme.CreateTooltipTextPaint();
                cartesian.TooltipBackgroundPaint = ChartTheme.CreateTooltipBackgroundPaint();
                break;

            case PieChart pie:
                pie.LegendTextPaint = ChartTheme.CreateLegendTextPaint();
                pie.TooltipTextPaint = ChartTheme.CreateTooltipTextPaint();
                pie.TooltipBackgroundPaint = ChartTheme.CreateTooltipBackgroundPaint();
                break;
        }
    }
}