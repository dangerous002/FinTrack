using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace FinTrack.Wpf.Charts;

/// <summary>
/// Цвета и размеры диаграмм. LiveCharts рисует через SkiaSharp, поэтому здесь SKColor, а не WPF-кисти.
/// Цвета берутся из ресурсов приложения (те же кисти, что у остального интерфейса): после смены темы
/// <see cref="Refresh"/> перечитывает их. Без запущенного приложения (в тестах) действует светлая палитра.
/// </summary>
public static class ChartTheme
{
    private sealed record Palette(SKColor Income, SKColor Expense, SKColor Trend, SKColor Text, SKColor Grid, SKColor NetWorth, SKColor Legend, SKColor TooltipText, SKColor TooltipBackground)
    {
        public static readonly Palette Light = new(
            SKColor.Parse("#1B7F4B"),
            SKColor.Parse("#B3261E"),
            SKColor.Parse("#C25A00"),
            SKColor.Parse("#5F6A7D"),
            SKColor.Parse("#E1E5EC"),
            SKColor.Parse("#2F5FD0"),
            SKColor.Parse("#44505F"),
            SKColor.Parse("#1B2330"),
            SKColor.Parse("#E1E5EC"));
    }

    // Подменяется целиком одним присваиванием, поэтому читать можно из любого потока.
    private static Palette _palette = Palette.Light;

    public static SKColor Income => _palette.Income;       // IncomeBrush
    public static SKColor Expense => _palette.Expense;     // ExpenseBrush
    public static SKColor Trend => _palette.Trend;         // TrendBrush
    public static SKColor Text => _palette.Text;           // TextMutedBrush
    public static SKColor Grid => _palette.Grid;           // BorderBrush
    public static SKColor NetWorth => _palette.NetWorth;   // AccentBrush

    public const double DonutInnerRadius = 52;
    public const double DonutRingWidth = 28;
    public const double BarMaxWidth = 24;
    public const double BarCornerRadius = 4;
    public const double TrendLineWidth = 2;

    /// <summary>Перечитывает цвета из ресурсов приложения. Вызывать в потоке интерфейса после смены темы.</summary>
    public static void Refresh()
    {
        var app = System.Windows.Application.Current;
        if (app is null)
            return;

        var light = Palette.Light;
        _palette = new Palette(
            Read(app, "IncomeBrush", light.Income),
            Read(app, "ExpenseBrush", light.Expense),
            Read(app, "TrendBrush", light.Trend),
            Read(app, "TextMutedBrush", light.Text),
            Read(app, "BorderBrush", light.Grid),
            Read(app, "AccentBrush", light.NetWorth),
            Read(app, "TextSecondaryBrush", light.Legend),
            Read(app, "TextPrimaryBrush", light.TooltipText),
            Read(app, "BorderBrush", light.TooltipBackground));
    }

    /// <summary>Цвет WPF → цвет SkiaSharp.</summary>
    public static SKColor ToSkColor(System.Windows.Media.Color color)
        => new(color.R, color.G, color.B, color.A);

    /// <summary>Новая заливка. Кисть нельзя делить между сериями, поэтому всегда новый экземпляр.</summary>
    public static SolidColorPaint Fill(SKColor color) 
        => new(color);

    public static SolidColorPaint Line(SKColor color, float width) 
        => new(color, width);

    // Для самих диаграмм (не для серий): каждая диаграмма получает свой экземпляр.
    public static SolidColorPaint CreateLegendTextPaint() 
        => Fill(_palette.Legend);

    public static SolidColorPaint CreateTooltipTextPaint() 
        => Fill(_palette.TooltipText);

    public static SolidColorPaint CreateTooltipBackgroundPaint() 
        => Fill(_palette.TooltipBackground);

    private static SKColor Read(System.Windows.Application app, string key, SKColor fallback)
        => app.TryFindResource(key) is System.Windows.Media.SolidColorBrush brush ? ToSkColor(brush.Color) : fallback;
}