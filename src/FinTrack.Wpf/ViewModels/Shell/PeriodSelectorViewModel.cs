using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Messages;
using FinTrack.Application.Settings;
using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Выбор периода (месяц, квартал, год) для дашборда и аналитики; общий для всего приложения.</summary>
public sealed class PeriodSelectorViewModel : ObservableObject
{
    #region Fields
    // Свои названия, а не культура: результат не зависит от настроек системы.
    private static readonly string[] MonthNames =
    [
        "Январь", "Февраль", "Март", "Апрель", "Май", "Июнь",
        "Июль", "Август", "Сентябрь", "Октябрь", "Ноябрь", "Декабрь"
    ];

    private readonly IClock _clock;
    private readonly IMessenger _messenger;

    // Дата внутри выбранного периода: по ней выбирается период при смене вида (месяц/квартал/год).
    private DateOnly _anchor;
    private Period _current;
    #endregion

    #region Constructor
    public PeriodSelectorViewModel(IClock clock, IMessenger messenger, ISettingsService? settings = null)
    {
        _clock = clock;
        _messenger = messenger;

        // Вид периода при запуске берётся из настроек; без настроек (тесты) это месяц.
        var kind = settings?.Current.DefaultPeriodKind ?? PeriodKind.Month;

        _anchor = clock.Today;
        _current = Period.Containing(kind, _anchor);

        PreviousCommand = new RelayCommand(GoPrevious);
        NextCommand = new RelayCommand(GoNext, () => CanGoNext);
        TodayCommand = new RelayCommand(GoToToday);
        SelectKindCommand = new RelayCommand<PeriodKind>(SelectKind);
    }
    #endregion

    #region Commands
    public IRelayCommand PreviousCommand { get; }
    public IRelayCommand NextCommand { get; }
    public IRelayCommand TodayCommand { get; }
    public IRelayCommand<PeriodKind> SelectKindCommand { get; }
    #endregion

    #region Properties
    public Period Current => _current;
    public PeriodKind Kind => _current.Kind;
    public bool IsMonth => Kind == PeriodKind.Month;
    public bool IsQuarter => Kind == PeriodKind.Quarter;
    public bool IsYear => Kind == PeriodKind.Year;

    public string Title => Kind switch
    {
        PeriodKind.Month => $"{MonthNames[_current.Start.Month - 1]} {_current.Start.Year}",
        PeriodKind.Quarter => $"{(_current.Start.Month - 1) / 3 + 1} квартал {_current.Start.Year}",
        _ => $"{_current.Start.Year} год"
    };

    public bool CanGoNext => _current.Next().Start <= _clock.Today;
    #endregion

    #region Methods
    private void GoPrevious()
    {
        var previous = _current.Previous();
        SetCurrent(previous, previous.Start);
    }

    private void GoNext()
    {
        if (!CanGoNext)
            return;

        var next = _current.Next();
        SetCurrent(next, next.Start);
    }

    private void GoToToday()
        => SetCurrent(Period.Containing(Kind, _clock.Today), _clock.Today);

    private void SelectKind(PeriodKind kind)
        => SetCurrent(Period.Containing(kind, _anchor), _anchor);

    private void SetCurrent(Period period, DateOnly anchor)
    {
        _anchor = anchor;
        if (period == _current)
            return;

        _current = period;
        OnPropertyChanged(nameof(Current));
        OnPropertyChanged(nameof(Kind));
        OnPropertyChanged(nameof(IsMonth));
        OnPropertyChanged(nameof(IsQuarter));
        OnPropertyChanged(nameof(IsYear));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(CanGoNext));
        NextCommand.NotifyCanExecuteChanged();

        _messenger.Send(new PeriodChanged(period));
    } 
    #endregion
}