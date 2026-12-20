using System.Text.Json;
using System.Text.Json.Serialization;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Settings;
using FinTrack.Domain.Enums;

namespace FinTrack.Infrastructure.Settings;

/// <summary>Хранит настройки в JSON-файле. Любой неразборчивый файл заменяется значениями по умолчанию.</summary>
public sealed class JsonSettingsService : ISettingsService
{
    // Перечисления пишутся словами ("Quarter"), а не числами: файл можно прочитать глазами.
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IAppLogger _logger;
    private readonly object _lock = new();

    public JsonSettingsService(IAppLogger logger, string filePath)
    {
        _logger = logger;
        FilePath = filePath;
        Current = Load();
    }

    public string FilePath { get; }

    public AppSettings Current { get; private set; }

    public void Save(AppSettings settings)
    {
        var normalized = Normalize(settings);

        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

            // Сначала временный файл, потом замена: сбой посреди записи не испортит рабочий файл.
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(normalized, Options));
            File.Move(temp, FilePath, overwrite: true);

            Current = normalized;
        }
    }

    private AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new AppSettings();

            var json = File.ReadAllText(FilePath);
            return Normalize(JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings());
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            _logger.Error("Не удалось прочитать настройки, используются значения по умолчанию", ex);
            return new AppSettings();
        }
    }

    // Число вне перечисления (файл правили руками) не должно доезжать до интерфейса.
    private static AppSettings Normalize(AppSettings settings) => settings with
    {
        DefaultPeriodKind = Enum.IsDefined(settings.DefaultPeriodKind) ? settings.DefaultPeriodKind : PeriodKind.Month,
        Theme = Enum.IsDefined(settings.Theme) ? settings.Theme : AppTheme.Light
    };
}