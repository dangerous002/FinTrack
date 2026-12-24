using FinTrack.Domain.Enums;

namespace FinTrack.Wpf.Services;

/// <summary>Где лежит словарь цветов каждой темы и как узнать его среди подключённых словарей.</summary>
public static class ThemeResources
{
    private const string Prefix = "/FinTrack.Wpf;component/Resources/";

    public static string GetPath(AppTheme theme)
        => theme == AppTheme.Dark ? Prefix + "Colors.Dark.xaml" : Prefix + "Colors.xaml";

    /// <summary>Словарь цветов (любой темы), а не другой словарь, например BrandColors.xaml.</summary>
    public static bool IsColorsDictionary(string? source)
    {
        if (string.IsNullOrEmpty(source))
            return false;

        var path = source.Replace('\\', '/');
        return path.EndsWith("/Colors.xaml", StringComparison.OrdinalIgnoreCase)
               || path.EndsWith("/Colors.Dark.xaml", StringComparison.OrdinalIgnoreCase)
               || string.Equals(path, "Colors.xaml", StringComparison.OrdinalIgnoreCase)
               || string.Equals(path, "Colors.Dark.xaml", StringComparison.OrdinalIgnoreCase);
    }
}