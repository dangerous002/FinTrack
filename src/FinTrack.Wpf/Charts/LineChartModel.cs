using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;

namespace FinTrack.Wpf.Charts;

/// <summary>Всё, что нужно линейному графику: серии и оси.</summary>
public sealed record LineChartModel(ISeries[] Series, Axis[] XAxes, Axis[] YAxes);