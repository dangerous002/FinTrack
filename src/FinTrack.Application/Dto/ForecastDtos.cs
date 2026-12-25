namespace FinTrack.Application.Dto;

/// <summary>Прогноз расходов одной категории верхнего уровня на следующий месяц.</summary>
public sealed record ForecastItemDto(
    int CategoryId, 
    string Name, 
    string Color, 
    decimal Amount);

/// <summary>Прогноз расходов на следующий месяц (правило 11).</summary>
/// <param name="Month">Первый день прогнозируемого месяца.</param>
/// <param name="Total">Сумма прогнозов по категориям.</param>
/// <param name="PreviousMonthTotal">Расходы последнего завершённого месяца, для сравнения.</param>
/// <param name="ChangePercent">Прогноз к прошлому месяцу; <c>null</c>, если в прошлом месяце расходов не было.</param>
/// <param name="MonthsUsed">Сколько завершённых месяцев истории взято в расчёт (0, если истории нет).</param>
/// <param name="Items">Категории по убыванию прогноза.</param>
public sealed record ExpenseForecastDto(
    DateOnly Month,
    decimal Total,
    decimal PreviousMonthTotal,
    decimal? ChangePercent,
    int MonthsUsed,
    IReadOnlyList<ForecastItemDto> Items);