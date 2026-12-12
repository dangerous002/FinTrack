using FinTrack.Domain.Enums;

namespace FinTrack.Domain.ValueObjects;

/// <summary>
/// Календарный период: месяц, квартал или год. Неизменяемое значение:
/// периоды с одинаковым видом и началом равны между собой.
/// </summary>
public sealed record Period
{
    private Period(PeriodKind kind, DateOnly start)
    {
        Kind = kind;
        Start = start;
    }

    public PeriodKind Kind { get; }

    /// <summary>Первый день периода.</summary>
    public DateOnly Start { get; }

    /// <summary>Последний день периода (включительно).</summary>
    public DateOnly End => throw new NotImplementedException();

    /// <summary>Сколько месяцев в периоде: 1, 3 или 12.</summary>
    public int Months => throw new NotImplementedException();

    /// <summary>Период нужного вида, внутри которого лежит дата.</summary>
    public static Period Containing(PeriodKind kind, DateOnly date) => throw new NotImplementedException();

    public Period Previous() => throw new NotImplementedException();

    public Period Next() => throw new NotImplementedException();

    /// <summary>Сдвиг на несколько периодов: отрицательное число идёт назад.</summary>
    public Period Shift(int periods) => throw new NotImplementedException();

    public bool Contains(DateOnly date) => throw new NotImplementedException();
}