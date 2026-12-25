using System.Windows;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.Charts;

namespace FinTrack.Wpf.Services;

public sealed class ThemeService : IThemeService
{
    public AppTheme Current { get; private set; } = AppTheme.Light;

    public void Apply(AppTheme theme)
    {
        var dictionaries = System.Windows.Application.Current.Resources.MergedDictionaries;

        var replacement = new ResourceDictionary
        {
            Source = new Uri(ThemeResources.GetPath(theme), UriKind.Relative)
        };

        // Новый словарь встаёт на то же место: порядок слияния остальных ресурсов не меняется.
        var existing = dictionaries.FirstOrDefault(d => ThemeResources.IsColorsDictionary(d.Source?.OriginalString))
                       ?? dictionaries.FirstOrDefault(d => ThemeResources.IsColorsDictionary(d.Source?.ToString()));
        var index = existing is null ? 0 : dictionaries.IndexOf(existing);

        if (existing is not null)
            dictionaries.RemoveAt(index);

        dictionaries.Insert(index, replacement);

        Current = theme;

        // Графики рисуются не кистями WPF: им нужно заново прочитать цвета темы.
        ChartTheme.Refresh();
    }
}