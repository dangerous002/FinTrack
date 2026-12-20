using System.Globalization;
using System.Text;
using FinTrack.Application.Abstractions;

namespace FinTrack.Infrastructure.Logging;

/// <summary>Пишет журнал в текстовые файлы, по одному на день: <c>fintrack-2026-11-20.log</c>.</summary>
public sealed class FileLogger : IAppLogger
{
    private const int KeepDays = 30;

    private readonly string _directory;
    private readonly Func<DateTime> _now;
    private readonly object _writeLock = new();

    /// <param name="directory">Папка журналов.</param>
    /// <param name="now">Источник времени; в тестах подменяется.</param>
    public FileLogger(string directory, Func<DateTime>? now = null)
    {
        _directory = directory;
        _now = now ?? (() => DateTime.Now);
        DeleteOldFiles();
    }

    public static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FinTrack", "logs");

    public void Info(string message) => Write("INFO", message, null);

    public void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        try
        {
            var time = _now();
            var text = new StringBuilder()
                .Append(time.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
                .Append(' ').Append(level).Append(' ').AppendLine(message);

            // ToString() у исключения содержит тип, сообщение, стек и вложенные исключения.
            if (exception is not null)
                text.AppendLine(exception.ToString());

            var fileName = $"fintrack-{time.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.log";

            // Запись из нескольких потоков (интерфейс, фоновые задачи) не должна перемешивать строки.
            lock (_writeLock)
            {
                Directory.CreateDirectory(_directory);
                File.AppendAllText(Path.Combine(_directory, fileName), text.ToString(), Encoding.UTF8);
            }
        }
        catch (Exception)
        {
            // Журнал не имеет права уронить приложение: диск полон или папка недоступна — молчим.
        }
    }

    private void DeleteOldFiles()
    {
        try
        {
            if (!Directory.Exists(_directory))
                return;

            var border = _now().AddDays(-KeepDays);
            foreach (var file in Directory.EnumerateFiles(_directory, "fintrack-*.log"))
            {
                if (File.GetLastWriteTime(file) < border)
                    File.Delete(file);
            }
        }
        catch (Exception)
        {
            // Не получилось почистить: старые файлы просто останутся.
        }
    }
}