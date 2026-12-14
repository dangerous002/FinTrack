using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Выбор периода (месяц, квартал, год) для дашборда и аналитики; общий для всего приложения.</summary>
public sealed class PeriodSelectorViewModel : ObservableObject
{
    // Заглушка: поля понадобятся в реализации (коммит 7), иначе CS9113/CS0414.
    private readonly IClock _clock;
    private readonly IMessenger _messenger;

    public PeriodSelectorViewModel(IClock clock, IMessenger messenger)
    {
        _clock = clock;
        _messenger = messenger;
    }

    public Period Current => throw new NotImplementedException();

    public PeriodKind Kind => throw new NotImplementedException();

    public bool IsMonth => throw new NotImplementedException();

    public bool IsQuarter => throw new NotImplementedException();

    public bool IsYear => throw new NotImplementedException();

    /// <summary>«Ноябрь 2026», «4 квартал 2026» или «2026 год».</summary>
    public string Title => throw new NotImplementedException();

    /// <summary>Можно ли перейти к следующему периоду (будущие недоступны).</summary>
    public bool CanGoNext => throw new NotImplementedException();

    public IRelayCommand PreviousCommand => throw new NotImplementedException();

    public IRelayCommand NextCommand => throw new NotImplementedException();

    public IRelayCommand TodayCommand => throw new NotImplementedException();

    public IRelayCommand<PeriodKind> SelectKindCommand => throw new NotImplementedException();
}