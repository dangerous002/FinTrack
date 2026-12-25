namespace FinTrack.Wpf.ViewModels;

/// <summary>Пункт списка фильтра; <c>Value = null</c> означает «Все».</summary>
public sealed record FilterOption<T>(T Value, string Name);