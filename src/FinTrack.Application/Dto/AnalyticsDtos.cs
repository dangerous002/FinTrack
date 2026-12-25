namespace FinTrack.Application.Dto;

/// <summary>Расходы одной категории верхнего уровня за период; подкатегории сложены в неё.</summary>
public sealed record CategoryExpenseDto(
    int CategoryId,
    string Name,
    string Color,
    decimal Amount,
    decimal SharePercent);

/// <summary>Структура расходов за период (кольцевая диаграмма).</summary>
/// <param name="Total">Сумма всех расходов за период.</param>
/// <param name="ChangePercent">Изменение к прошлому периоду; <c>null</c>, если в прошлом периоде расходов не было.</param>
/// <param name="Categories">Категории по убыванию суммы.</param>
public sealed record ExpenseBreakdownDto(
    decimal Total,
    decimal? ChangePercent,
    IReadOnlyList<CategoryExpenseDto> Categories);

/// <summary>Доходы и расходы за календарный месяц (<paramref name="Month"/> — первый день месяца).</summary>
public sealed record MonthlyTotalsDto(DateOnly Month, decimal Income, decimal Expense);

/// <summary>Чистый капитал: значение, изменение в рублях и в процентах к прошлому периоду.</summary>
/// <param name="AccountsValue">Часть капитала в остатках активных счетов.</param>
/// <param name="PortfoliosValue">Часть капитала в стоимости портфелей.</param>
/// <param name="AssetsValue">Часть капитала в стоимости имущества («На складе» и «В продаже»).</param>
public sealed record NetWorthDto(
    decimal Value,
    decimal Change,
    decimal? ChangePercent,
    decimal AccountsValue = 0m,
    decimal PortfoliosValue = 0m,
    decimal AssetsValue = 0m);

/// <summary>Чистый капитал на конец месяца (<paramref name="Month"/> — первый день месяца).</summary>
public sealed record NetWorthPointDto(
    DateOnly Month, 
    decimal Value);