using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace FinTrack.Wpf.Charts;

/// <summary>Всё, что нужно столбчатой диаграмме: серии и оси.</summary>
public sealed record BarChartModel(ISeries[] Series, Axis[] XAxes, Axis[] YAxes);