using FinTrack.Application.Settings;
using FinTrack.Domain.Enums;
using FinTrack.Infrastructure.Settings;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Settings;

public sealed class JsonSettingsServiceTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "fintrack-tests-" + Guid.NewGuid().ToString("N"));

    private readonly FakeLogger _logger = new();

    private string FilePath => Path.Combine(_directory, "settings.json");

    [Fact]
    public void NoFile_UsesDefaults()
    {
        var service = new JsonSettingsService(_logger, FilePath);

        Assert.Equal(new AppSettings(), service.Current);
        Assert.Empty(_logger.Errors);
    }

    [Fact]
    public void Save_ThenNewInstance_ReadsSameValues()
    {
        new JsonSettingsService(_logger, FilePath)
            .Save(new AppSettings(PeriodKind.Quarter, AppTheme.Dark));

        var reloaded = new JsonSettingsService(_logger, FilePath);

        Assert.Equal(new AppSettings(PeriodKind.Quarter, AppTheme.Dark), reloaded.Current);
    }

    [Fact]
    public void Save_UpdatesCurrent_AndWritesEnumsAsWords()
    {
        var service = new JsonSettingsService(_logger, FilePath);

        service.Save(new AppSettings(PeriodKind.Year));

        Assert.Equal(PeriodKind.Year, service.Current.DefaultPeriodKind);
        Assert.Contains("\"Year\"", File.ReadAllText(FilePath));
    }

    [Fact]
    public void Save_CreatesMissingFolder_AndLeavesNoTemporaryFile()
    {
        var service = new JsonSettingsService(_logger, FilePath);

        service.Save(new AppSettings());

        Assert.True(File.Exists(FilePath));
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public void CorruptFile_UsesDefaultsAndWritesToLog()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, "{ это не json");

        var service = new JsonSettingsService(_logger, FilePath);

        Assert.Equal(new AppSettings(), service.Current);
        Assert.Single(_logger.Errors);
    }

    [Fact]
    public void UnknownEnumNumber_FallsBackToDefaultForThatFieldOnly()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath, "{ \"DefaultPeriodKind\": 99, \"Theme\": \"Dark\" }");

        var service = new JsonSettingsService(_logger, FilePath);

        Assert.Equal(PeriodKind.Month, service.Current.DefaultPeriodKind);
        Assert.Equal(AppTheme.Dark, service.Current.Theme);
    }

    [Fact]
    public void Save_WhenFolderCannotBeCreated_Throws_AndKeepsCurrent()
    {
        // Файл вместо папки: каталог внутри файла создать нельзя.
        Directory.CreateDirectory(_directory);
        var blocker = Path.Combine(_directory, "blocker");
        File.WriteAllText(blocker, "x");
        var service = new JsonSettingsService(_logger, Path.Combine(blocker, "settings.json"));

        Assert.ThrowsAny<IOException>(() => service.Save(new AppSettings(PeriodKind.Year)));
        Assert.Equal(new AppSettings(), service.Current);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}