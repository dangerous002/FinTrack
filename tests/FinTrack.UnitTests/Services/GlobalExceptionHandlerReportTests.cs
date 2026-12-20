using FinTrack.Domain.Exceptions;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.Services;

namespace FinTrack.UnitTests.Services;

public class GlobalExceptionHandlerReportTests
{
    private readonly FakeLogger _logger = new();
    private readonly List<string> _shown = [];

    [Fact]
    public void Report_WritesExceptionToLogAndShowsGenericMessage()
    {
        var handler = new GlobalExceptionHandler(_shown.Add, _logger);
        var exception = new InvalidOperationException("секретные детали");

        handler.Report(exception, "поток интерфейса");

        var entry = Assert.Single(_logger.Errors);
        Assert.Contains("поток интерфейса", entry.Message);
        Assert.Same(exception, entry.Exception);
        // Пользователь деталей не видит.
        Assert.Equal([GlobalExceptionHandler.GenericMessage], _shown);
    }

    [Fact]
    public void Report_BusinessRule_ShowsItsMessage()
    {
        var handler = new GlobalExceptionHandler(_shown.Add, _logger);

        handler.Report(new BusinessRuleException("Сумма должна быть больше нуля"), "тест");

        Assert.Equal(["Сумма должна быть больше нуля"], _shown);
    }

    [Fact]
    public void Report_DatabaseUnavailable_ShowsItsMessage()
    {
        var handler = new GlobalExceptionHandler(_shown.Add, _logger);

        handler.Report(new DatabaseUnavailableException("Файл занят", new Exception()), "тест");

        Assert.Equal(["Файл занят"], _shown);
    }

    [Fact]
    public void Report_WithoutLogger_StillShowsMessage()
    {
        var handler = new GlobalExceptionHandler(_shown.Add);

        handler.Report(new InvalidOperationException(), "тест");

        Assert.Single(_shown);
    }

    [Fact]
    public void GetUserMessage_UnwrapsAggregateException()
    {
        var aggregate = new AggregateException(new BusinessRuleException("правило"));

        Assert.Equal("правило", GlobalExceptionHandler.GetUserMessage(aggregate));
    }
}