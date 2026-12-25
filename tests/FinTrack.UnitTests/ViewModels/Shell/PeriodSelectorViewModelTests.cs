using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Messages;
using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;
using FinTrack.UnitTests.Fakes;
using FinTrack.Wpf.ViewModels;

namespace FinTrack.UnitTests.ViewModels;

public class PeriodSelectorViewModelTests
{
    // «Сегодня» по умолчанию 20.11.2026 (FixedClock).
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly List<Period> _changes = [];
    private readonly PeriodSelectorViewModel _viewModel;

    public PeriodSelectorViewModelTests()
    {
        _viewModel = new PeriodSelectorViewModel(new FixedClock(), _messenger);
        _messenger.Register<PeriodChanged>(this, (_, message) => _changes.Add(message.Period));
    }

    [Fact]
    public void Initially_SelectsCurrentMonth()
    {
        Assert.Equal(Period.Containing(PeriodKind.Month, new DateOnly(2026, 11, 20)), _viewModel.Current);
        Assert.Equal("Ноябрь 2026", _viewModel.Title);
        Assert.True(_viewModel.IsMonth);
        Assert.False(_viewModel.IsQuarter);
        Assert.False(_viewModel.IsYear);
    }

    [Fact]
    public void PreviousCommand_MovesToPreviousMonth_AndSendsMessage()
    {
        _viewModel.PreviousCommand.Execute(null);

        Assert.Equal("Октябрь 2026", _viewModel.Title);
        Assert.Equal(new DateOnly(2026, 10, 1), _viewModel.Current.Start);
        Assert.Equal([_viewModel.Current], _changes);
    }

    [Fact]
    public void NextCommand_AfterPrevious_ReturnsToCurrentMonth()
    {
        _viewModel.PreviousCommand.Execute(null);

        _viewModel.NextCommand.Execute(null);

        Assert.Equal("Ноябрь 2026", _viewModel.Title);
        Assert.Equal(2, _changes.Count);
    }

    [Fact]
    public void CanGoNext_CurrentPeriod_IsFalse_AndNextDoesNothing()
    {
        Assert.False(_viewModel.CanGoNext);
        Assert.False(_viewModel.NextCommand.CanExecute(null));

        _viewModel.NextCommand.Execute(null);

        Assert.Equal("Ноябрь 2026", _viewModel.Title);
        Assert.Empty(_changes);
    }

    [Fact]
    public void CanGoNext_PastPeriod_IsTrue()
    {
        _viewModel.PreviousCommand.Execute(null);

        Assert.True(_viewModel.CanGoNext);
        Assert.True(_viewModel.NextCommand.CanExecute(null));
    }

    [Fact]
    public void SelectKindCommand_Quarter_ShowsQuarterContainingToday()
    {
        _viewModel.SelectKindCommand.Execute(PeriodKind.Quarter);

        Assert.True(_viewModel.IsQuarter);
        Assert.Equal("4 квартал 2026", _viewModel.Title);
        Assert.Equal(new DateOnly(2026, 10, 1), _viewModel.Current.Start);
    }

    [Fact]
    public void SelectKindCommand_Year_ShowsYear()
    {
        _viewModel.SelectKindCommand.Execute(PeriodKind.Year);

        Assert.True(_viewModel.IsYear);
        Assert.Equal("2026 год", _viewModel.Title);
    }

    [Fact]
    public void SelectKindCommand_QuarterAndBack_ReturnsToSameMonth()
    {
        _viewModel.SelectKindCommand.Execute(PeriodKind.Quarter);
        _viewModel.SelectKindCommand.Execute(PeriodKind.Month);

        Assert.Equal("Ноябрь 2026", _viewModel.Title);
    }

    [Fact]
    public void SelectKindCommand_AfterMovingBack_KeepsThePlaceInTime()
    {
        _viewModel.PreviousCommand.Execute(null); // октябрь
        _viewModel.PreviousCommand.Execute(null); // сентябрь

        _viewModel.SelectKindCommand.Execute(PeriodKind.Quarter);

        Assert.Equal("3 квартал 2026", _viewModel.Title);
    }

    [Fact]
    public void SelectKindCommand_SameKind_DoesNotSendMessage()
    {
        _viewModel.SelectKindCommand.Execute(PeriodKind.Month);

        Assert.Empty(_changes);
    }

    [Fact]
    public void TodayCommand_ReturnsToCurrentPeriodOfSameKind()
    {
        _viewModel.SelectKindCommand.Execute(PeriodKind.Quarter);
        _viewModel.PreviousCommand.Execute(null); // 3 квартал

        _viewModel.TodayCommand.Execute(null);

        Assert.Equal("4 квартал 2026", _viewModel.Title);
        Assert.Equal(_viewModel.Current, _changes[^1]);
    }

    [Fact]
    public void PreviousCommand_RaisesPropertyChangedForTitle()
    {
        var raised = new List<string?>();
        _viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        _viewModel.PreviousCommand.Execute(null);

        Assert.Contains(nameof(PeriodSelectorViewModel.Title), raised);
        Assert.Contains(nameof(PeriodSelectorViewModel.CanGoNext), raised);
    }
}