using FinTrack.Infrastructure.Logging;

namespace FinTrack.UnitTests.Logging;

public sealed class FileLoggerTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "fintrack-tests-" + Guid.NewGuid().ToString("N"));

    private DateTime _now = new(2026, 11, 20, 14, 30, 5);

    [Fact]
    public void Info_WritesTimeLevelAndMessage()
    {
        var logger = new FileLogger(_directory, () => _now);

        logger.Info("Запуск приложения");

        var text = File.ReadAllText(Path.Combine(_directory, "fintrack-2026-11-20.log"));
        Assert.Contains("2026-11-20 14:30:05.000 INFO Запуск приложения", text);
    }

    [Fact]
    public void Error_WritesExceptionTypeAndMessage()
    {
        var logger = new FileLogger(_directory, () => _now);

        logger.Error("Сбой", new InvalidOperationException("причина"));

        var text = File.ReadAllText(Path.Combine(_directory, "fintrack-2026-11-20.log"));
        Assert.Contains("ERROR Сбой", text);
        Assert.Contains("System.InvalidOperationException: причина", text);
    }

    [Fact]
    public void NewDay_WritesToNewFile()
    {
        var logger = new FileLogger(_directory, () => _now);

        logger.Info("первый день");
        _now = _now.AddDays(1);
        logger.Info("второй день");

        Assert.True(File.Exists(Path.Combine(_directory, "fintrack-2026-11-20.log")));
        Assert.True(File.Exists(Path.Combine(_directory, "fintrack-2026-11-21.log")));
    }

    [Fact]
    public void SeveralMessages_AreAppendedToTheSameFile()
    {
        var logger = new FileLogger(_directory, () => _now);

        logger.Info("раз");
        logger.Info("два");

        var lines = File.ReadAllLines(Path.Combine(_directory, "fintrack-2026-11-20.log"));
        Assert.Equal(2, lines.Length);
    }

    [Fact]
    public void UnavailableDirectory_DoesNotThrow()
    {
        // Файл вместо папки: создать каталог внутри файла нельзя.
        Directory.CreateDirectory(_directory);
        var file = Path.Combine(_directory, "not-a-folder");
        File.WriteAllText(file, "x");
        var logger = new FileLogger(Path.Combine(file, "logs"), () => _now);

        var exception = Record.Exception(() =>
        {
            logger.Info("сообщение");
            logger.Error("ошибка", new Exception("x"));
        });

        Assert.Null(exception);
    }

    [Fact]
    public void Constructor_DeletesLogFilesOlderThanThirtyDays()
    {
        Directory.CreateDirectory(_directory);
        var old = Path.Combine(_directory, "fintrack-2026-09-01.log");
        var recent = Path.Combine(_directory, "fintrack-2026-11-19.log");
        var other = Path.Combine(_directory, "notes.txt");
        foreach (var path in new[] { old, recent, other })
            File.WriteAllText(path, "x");
        File.SetLastWriteTime(old, _now.AddDays(-40));
        File.SetLastWriteTime(recent, _now.AddDays(-1));
        File.SetLastWriteTime(other, _now.AddDays(-40));

        _ = new FileLogger(_directory, () => _now);

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(recent));
        Assert.True(File.Exists(other)); // чужие файлы не трогаем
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