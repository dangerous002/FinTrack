using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Domain.Exceptions;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.Services;

namespace FinTrack.UnitTests.Services;

public class LoadErrorReporterTests
{
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly FakeLogger _logger = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly LoadErrorReporter _reporter;
    private DateTime _now = new(2026, 11, 20, 12, 0, 0);

    public LoadErrorReporterTests()
    {
        _reporter = new LoadErrorReporter(_logger, _dialogs, _messenger, () => _now);
    }

    [Fact]
    public void LoadFailed_WritesToLogAndShowsGenericLoadMessage()
    {
        var error = new InvalidOperationException("технические детали");

        _messenger.Send(new LoadFailed(error));

        Assert.Same(error, Assert.Single(_logger.Errors).Exception);
        Assert.Equal([LoadErrorReporter.LoadErrorMessage], _dialogs.Errors);
    }

    [Fact]
    public void LoadFailed_DatabaseUnavailable_ShowsItsMessage()
    {
        _messenger.Send(new LoadFailed(new DatabaseUnavailableException("Файл занят", new Exception())));

        Assert.Equal(["Файл занят"], _dialogs.Errors);
    }

    [Fact]
    public void SeveralFailuresInARow_ShowOneDialogButLogEveryone()
    {
        _messenger.Send(new LoadFailed(new Exception("1")));
        _now = _now.AddSeconds(2);
        _messenger.Send(new LoadFailed(new Exception("2")));
        _messenger.Send(new LoadFailed(new Exception("3")));

        Assert.Single(_dialogs.Errors);
        Assert.Equal(3, _logger.Errors.Count);
    }

    [Fact]
    public void FailureAfterPause_ShowsDialogAgain()
    {
        _messenger.Send(new LoadFailed(new Exception("1")));
        _now = _now.AddSeconds(11);
        _messenger.Send(new LoadFailed(new Exception("2")));

        Assert.Equal(2, _dialogs.Errors.Count);
    }
}