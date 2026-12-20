using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Settings;
using FinTrack.Domain.Enums;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class PeriodSelectorDefaultKindTests
{
    // «Сегодня» 20.11.2026 (FixedClock).
    private readonly StrongReferenceMessenger _messenger = new();

    [Fact]
    public void NoSettings_StartsWithMonth()
    {
        var selector = new PeriodSelectorViewModel(new FixedClock(), _messenger);

        Assert.True(selector.IsMonth);
        Assert.Equal("Ноябрь 2026", selector.Title);
    }

    [Fact]
    public void QuarterSetting_StartsWithCurrentQuarter()
    {
        var settings = new FakeSettingsService(new AppSettings(PeriodKind.Quarter));

        var selector = new PeriodSelectorViewModel(new FixedClock(), _messenger, settings);

        Assert.True(selector.IsQuarter);
        Assert.Equal("4 квартал 2026", selector.Title);
    }

    [Fact]
    public void YearSetting_StartsWithCurrentYear()
    {
        var settings = new FakeSettingsService(new AppSettings(PeriodKind.Year));

        var selector = new PeriodSelectorViewModel(new FixedClock(), _messenger, settings);

        Assert.True(selector.IsYear);
        Assert.Equal("2026 год", selector.Title);
    }

    [Fact]
    public void ChangingSettingLater_DoesNotMoveCurrentPeriod()
    {
        var settings = new FakeSettingsService();
        var selector = new PeriodSelectorViewModel(new FixedClock(), _messenger, settings);

        settings.Save(new AppSettings(PeriodKind.Year));

        Assert.True(selector.IsMonth);
    }
}