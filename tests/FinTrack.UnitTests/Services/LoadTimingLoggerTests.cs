using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.Services;

namespace FinTrack.UnitTests.Services;

public class LoadTimingLoggerTests
{
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly FakeLogger _logger = new();
    private readonly LoadTimingLogger _timing;

    public LoadTimingLoggerTests()
    {
        _timing = new LoadTimingLogger(_logger, _messenger);
    }

    [Fact]
    public void FastLoad_IsNotLogged()
    {
        _messenger.Send(new LoadMeasured("DashboardViewModel", TimeSpan.FromMilliseconds(20)));

        Assert.Empty(_logger.Infos);
    }

    [Fact]
    public void SlowerThanThreshold_IsLoggedWithNameAndMilliseconds()
    {
        _messenger.Send(new LoadMeasured("DashboardViewModel", TimeSpan.FromMilliseconds(312)));

        Assert.Equal(["Загрузка DashboardViewModel: 312 мс"], _logger.Infos);
    }

    [Fact]
    public void OverOneSecond_IsMarkedAsLimitExceeded()
    {
        _messenger.Send(new LoadMeasured("TransactionsViewModel", TimeSpan.FromMilliseconds(1500)));

        var line = Assert.Single(_logger.Infos);
        Assert.Contains("1500 мс", line);
        Assert.Contains("ПРЕВЫШЕН", line);
    }
}