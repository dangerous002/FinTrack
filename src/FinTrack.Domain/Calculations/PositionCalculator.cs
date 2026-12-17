using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.ValueObjects;

namespace FinTrack.Domain.Calculations;

/// <summary>Расчёты по позиции (правило 9 ТЗ). Количество и цена не хранятся, а вычисляются из сделок.</summary>
public static class PositionCalculator
{
    /// <summary>Количество, средняя цена, вложенные средства, стоимость и прибыль по сделкам позиции.</summary>
    public static PositionStats Calculate(decimal currentPrice, IEnumerable<Deal> deals)
    {
        var quantity = 0m;
        var invested = 0m;

        // Порядок важен: средняя цена зависит от того, сколько бумаг было в позиции в момент покупки.
        foreach (var deal in deals.OrderBy(d => d.Date).ThenBy(d => d.Id))
        {
            if (deal.Type == DealType.Buy)
            {
                quantity += deal.Quantity;
                invested += deal.Quantity * deal.Price;
            }
            else
            {
                // Правило 6 проверяет сервис; здесь количество просто не уходит ниже нуля.
                var sold = Math.Min(deal.Quantity, quantity);

                // Вложенные средства уменьшаются пропорционально проданной доле: средняя цена остаётся прежней.
                if (quantity > 0m)
                    invested = invested * (quantity - sold) / quantity;

                quantity -= sold;
            }
        }

        var averagePrice = quantity > 0m ? invested / quantity : 0m;
        var value = quantity * currentPrice;
        var profit = value - invested;
        decimal? profitPercent = invested > 0m ? profit / invested * 100m : null;

        return new PositionStats(quantity, averagePrice, invested, value, profit, profitPercent);
    }

    /// <summary>Количество в позиции: покупки минус продажи (для правила 6).</summary>
    public static decimal GetQuantity(IEnumerable<Deal> deals)
        => deals.Sum(d => d.Type == DealType.Buy ? d.Quantity : -d.Quantity);
}