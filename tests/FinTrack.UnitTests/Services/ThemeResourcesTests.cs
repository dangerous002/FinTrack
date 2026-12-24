using System.Xml.Linq;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.Services;

namespace FinTrack.UnitTests.Services;

public class ThemeResourcesTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";
    private static readonly XNamespace Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    [Fact]
    public void GetPath_PicksDictionaryByTheme()
    {
        Assert.Equal("/FinTrack.Wpf;component/Resources/Colors.xaml", ThemeResources.GetPath(AppTheme.Light));
        Assert.Equal("/FinTrack.Wpf;component/Resources/Colors.Dark.xaml", ThemeResources.GetPath(AppTheme.Dark));
    }

    [Theory]
    [InlineData("Resources/Colors.xaml")]
    [InlineData("/FinTrack.Wpf;component/Resources/Colors.Dark.xaml")]
    [InlineData("pack://application:,,,/FinTrack.Wpf;component/Resources/Colors.xaml")]
    [InlineData("Colors.xaml")]
    public void IsColorsDictionary_RecognizesColorDictionaries(string source)
    {
        Assert.True(ThemeResources.IsColorsDictionary(source));
    }

    [Theory]
    [InlineData("Resources/Controls.xaml")]
    [InlineData("Resources/BrandColors.xaml")]
    [InlineData("")]
    [InlineData(null)]
    public void IsColorsDictionary_IgnoresOtherDictionaries(string? source)
    {
        Assert.False(ThemeResources.IsColorsDictionary(source));
    }

    // Забыли ключ в одной из тем: в ней кисть не нашлась бы, и элемент остался бы без цвета.
    [Fact]
    public void LightAndDarkDictionaries_DefineTheSameKeys()
    {
        Assert.Equal(KeysOf("Colors.xaml").Order(), KeysOf("Colors.Dark.xaml").Order());
    }

    [Theory]
    [InlineData("Colors.xaml")]
    [InlineData("Colors.Dark.xaml")]
    public void ColorValues_AreSixDigitHex(string file)
    {
        var colors = LoadBrushes(file).Select(b => (string?)b.Attribute("Color")).ToList();

        Assert.NotEmpty(colors);
        Assert.All(colors, c => Assert.Matches("^#[0-9A-Fa-f]{6}$", c ?? string.Empty));
    }

    private static IEnumerable<string> KeysOf(string file)
        => LoadBrushes(file).Select(b => (string)b.Attribute(Xaml + "Key")!);

    private static IEnumerable<XElement> LoadBrushes(string file)
        => XDocument.Load(PathOf(file)).Descendants(Presentation + "SolidColorBrush");

    // Словари — исходники проекта, тест находит их, поднимаясь от папки сборки к корню репозитория.
    private static string PathOf(string file)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "FinTrack.Wpf", "Resources", file);
            if (File.Exists(candidate))
                return candidate;
            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Не найден файл ресурсов {file}.");
    }
}