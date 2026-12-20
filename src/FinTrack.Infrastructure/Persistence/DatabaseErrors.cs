using FinTrack.Domain.Exceptions;
using Microsoft.Data.Sqlite;

namespace FinTrack.Infrastructure.Persistence;

/// <summary>Переводит технические ошибки SQLite и файловой системы в понятные пользователю сообщения.</summary>
public static class DatabaseErrors
{
    public const string BusyMessage =
        "Файл базы данных занят другой программой. Закройте другие окна FinTrack и повторите.";

    public const string CorruptMessage =
        "Файл базы данных повреждён. Восстановите его из резервной копии (копии файла базы данных).";

    public const string NoAccessMessage =
        "Файл базы данных недоступен. Проверьте права на папку с данными и свободное место на диске.";

    public const string UnknownMessage =
        "Не удалось открыть базу данных. Подробности записаны в журнал.";

    // Первичные коды ошибок SQLite: https://www.sqlite.org/rescode.html
    private const int Busy = 5, Locked = 6, ReadOnly = 8, IoError = 10, Corrupt = 11, Full = 13, CantOpen = 14, NotADatabase = 26;

    public static DatabaseUnavailableException Translate(Exception exception)
    {
        var sqliteCode = Find<SqliteException>(exception)?.SqliteErrorCode;

        var message = sqliteCode switch
        {
            Busy or Locked => BusyMessage,
            Corrupt or NotADatabase => CorruptMessage,
            ReadOnly or IoError or Full or CantOpen => NoAccessMessage,
            _ when Find<IOException>(exception) is not null
                || Find<UnauthorizedAccessException>(exception) is not null => NoAccessMessage,
            _ => UnknownMessage
        };

        return new DatabaseUnavailableException(message, exception);
    }

    // EF Core часто оборачивает ошибку SQLite в другое исключение: ищем по цепочке вложенных.
    private static T? Find<T>(Exception exception) where T : Exception
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is T match)
                return match;
        }

        return null;
    }
}