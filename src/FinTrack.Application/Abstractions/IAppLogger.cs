namespace FinTrack.Application.Abstractions;

/// <summary>Журнал событий приложения (ТЗ 4.2: ошибки записываются в файл).</summary>
public interface IAppLogger
{
    void Info(string message);

    void Error(string message, Exception? exception = null);
}