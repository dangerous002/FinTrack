using FinTrack.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;

namespace FinTrack.UnitTests.Persistence;

public class DatabaseErrorsTests
{
    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public void Translate_LockedDatabase_SaysFileIsBusy(int code)
    {
        var result = DatabaseErrors.Translate(new SqliteException("locked", code));

        Assert.Equal(DatabaseErrors.BusyMessage, result.Message);
    }

    [Theory]
    [InlineData(11)]
    [InlineData(26)]
    public void Translate_CorruptDatabase_SaysFileIsCorrupt(int code)
    {
        var result = DatabaseErrors.Translate(new SqliteException("corrupt", code));

        Assert.Equal(DatabaseErrors.CorruptMessage, result.Message);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(10)]
    [InlineData(13)]
    [InlineData(14)]
    public void Translate_AccessProblem_SaysFileIsUnavailable(int code)
    {
        var result = DatabaseErrors.Translate(new SqliteException("cannot open", code));

        Assert.Equal(DatabaseErrors.NoAccessMessage, result.Message);
    }

    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    public void Translate_FileSystemError_SaysFileIsUnavailable(Type exceptionType)
    {
        var exception = (Exception)Activator.CreateInstance(exceptionType, "нет доступа")!;

        var result = DatabaseErrors.Translate(exception);

        Assert.Equal(DatabaseErrors.NoAccessMessage, result.Message);
    }

    [Fact]
    public void Translate_FindsSqliteErrorInsideWrapperException()
    {
        var wrapped = new InvalidOperationException("обёртка", new SqliteException("locked", 5));

        var result = DatabaseErrors.Translate(wrapped);

        Assert.Equal(DatabaseErrors.BusyMessage, result.Message);
    }

    [Fact]
    public void Translate_UnknownError_GivesGenericMessage()
    {
        var result = DatabaseErrors.Translate(new InvalidOperationException("что-то"));

        Assert.Equal(DatabaseErrors.UnknownMessage, result.Message);
    }

    [Fact]
    public void Translate_KeepsOriginalExceptionForTheLog()
    {
        var original = new SqliteException("locked", 5);

        var result = DatabaseErrors.Translate(original);

        Assert.Same(original, result.InnerException);
    }
}