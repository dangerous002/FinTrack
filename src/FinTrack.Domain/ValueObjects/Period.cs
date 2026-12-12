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

    /// <summary>Последний день периода (включительно): день перед началом следующего периода.</summary>
    public DateOnly End => Next().Start.AddDays(-1);

    /// <summary>Сколько месяцев в периоде: 1, 3 или 12.</summary>
    public int Months => Kind switch
    {
        PeriodKind.Month => 1,
        PeriodKind.Quarter => 3,
        PeriodKind.Year => 12,
        _ => throw new ArgumentOutOfRangeException(nameof(Kind), Kind, "Неизвестный вид периода.")
    };

    /// <summary>Период нужного вида, внутри которого лежит дата.</summary>
    public static Period Containing(PeriodKind kind, DateOnly date)
    {
        var start = kind switch
        {
            PeriodKind.Month => new DateOnly(date.Year, date.Month, 1),

            // Кварталы начинаются с месяцев 1, 4, 7, 10: (месяц − 1) / 3 — номер квартала с нуля.
            PeriodKind.Quarter => new DateOnly(date.Year, (date.Month - 1) / 3 * 3 + 1, 1),

            PeriodKind.Year => new DateOnly(date.Year, 1, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Неизвестный вид периода.")
        };

        return new Period(kind, start);
    }

    public Period Previous() => Shift(-1);

    public Period Next() => Shift(1);

    /// <summary>Сдвиг на несколько периодов: отрицательное число идёт назад.</summary>
    public Period Shift(int periods) => new(Kind, Start.AddMonths(Months * periods));

    public bool Contains(DateOnly date) => date >= Start && date <= End;
}