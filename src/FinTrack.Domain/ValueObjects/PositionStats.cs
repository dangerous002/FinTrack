namespace FinTrack.Domain.ValueObjects;

/// <summary>Результат расчёта по позиции (правило 9 ТЗ).</summary>
/// <param name="Quantity">Количество в позиции после всех сделок.</param>
/// <param name="AveragePrice">Средняя цена покупки остатка; 0, если позиция пуста.</param>
/// <param name="Invested">Вложенные средства: количество × средняя цена покупки.</param>
/// <param name="Value">Стоимость: количество × текущая цена.</param>
/// <param name="Profit">Прибыль (убыток): стоимость минус вложенные средства.</param>
/// <param name="ProfitPercent">Прибыль в процентах от вложенных; null, если вложено 0.</param>
public readonly record struct PositionStats(
    decimal Quantity,
    decimal AveragePrice,
    decimal Invested,
    decimal Value,
    decimal Profit,
    decimal? ProfitPercent);