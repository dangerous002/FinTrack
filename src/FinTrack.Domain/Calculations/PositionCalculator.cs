using FinTrack.Domain.Entities;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Domain.Calculations;

/// <summary>Расчёты по позиции (правило 9 ТЗ). Количество и цена не хранятся, а вычисляются из сделок.</summary>
public static class PositionCalculator
{
    /// <summary>Количество, средняя цена, вложенные средства, стоимость и прибыль по сделкам позиции.</summary>
    public static PositionStats Calculate(decimal currentPrice, IEnumerable<Deal> deals)
        => throw new NotImplementedException();

    /// <summary>Количество в позиции: покупки минус продажи (для правила 6).</summary>
    public static decimal GetQuantity(IEnumerable<Deal> deals)
        => throw new NotImplementedException();
}