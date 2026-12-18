using FinTrack.Application.Dto;
using FinTrack.Domain.Enums;
using FinTrack.Wpf.Converters;
using FinTrack.Wpf.Formatting;

namespace FinTrack.Wpf.ViewModels;

internal static class InvestmentFormats
{
    /// <summary>«+250,00 ₽ (+25,0 %)»; для пустой позиции или портфеля прочерк.</summary>
    public static string Profit(decimal invested, decimal value, decimal profit, decimal? percent)
    {
        if (invested == 0m && value == 0m)
            return "—";

        return percent is { } p
            ? $"{TextFormats.SignedMoney(profit)} ({TextFormats.Percent(p)})"
            : TextFormats.SignedMoney(profit);
    }

    public static string InstrumentName(InstrumentType type) => type switch
    {
        InstrumentType.Stock => "Акция",
        InstrumentType.Bond => "Облигация",
        InstrumentType.Crypto => "Криптовалюта",
        InstrumentType.PreciousMetal => "Драгоценный металл",
        _ => type.ToString()
    };
}

/// <summary>Строка позиции в таблице портфеля: готовые тексты и признак прибыли или убытка.</summary>
public sealed class PositionRowItem
{
    public PositionRowItem(PositionSummary position)
    {
        Position = position;
    }

    public PositionSummary Position { get; }

    public string Name => Position.Name;

    public string TypeName => InvestmentFormats.InstrumentName(Position.InstrumentType);

    public bool IsArchived => Position.IsArchived;

    /// <summary>Есть что продавать: кнопка «Продать» доступна только тогда.</summary>
    public bool HasHoldings => Position.Quantity > 0m;

    public string QuantityText => NumberInput.ToText(Position.Quantity);

    public string AveragePriceText => Position.Quantity > 0m ? MoneyConverter.FormatMoney(Position.AveragePrice) : "—";

    public string InvestedText => MoneyConverter.FormatMoney(Position.Invested);

    public string PriceText => MoneyConverter.FormatMoney(Position.CurrentPrice);

    public string ValueText => MoneyConverter.FormatMoney(Position.Value);

    public string ProfitText
        => InvestmentFormats.Profit(Position.Invested, Position.Value, Position.Profit, Position.ProfitPercent);

    public bool IsProfit => Position.Profit > 0m;

    public bool IsLoss => Position.Profit < 0m;
}

/// <summary>Портфель на странице: итоги и список позиций.</summary>
public sealed class PortfolioItem
{
    public PortfolioItem(PortfolioSummary summary)
    {
        Summary = summary;
        Positions = summary.Positions.Select(p => new PositionRowItem(p)).ToList();
    }

    public PortfolioSummary Summary { get; }

    public int Id => Summary.Id;

    public string Name => Summary.Name;

    public bool IsArchived => Summary.IsArchived;

    public IReadOnlyList<PositionRowItem> Positions { get; }

    public bool HasNoPositions => Positions.Count == 0;

    public string InvestedText => MoneyConverter.FormatMoney(Summary.Invested);

    public string ValueText => MoneyConverter.FormatMoney(Summary.Value);

    public string ProfitText
        => InvestmentFormats.Profit(Summary.Invested, Summary.Value, Summary.Profit, Summary.ProfitPercent);

    public bool IsProfit => Summary.Profit > 0m;

    public bool IsLoss => Summary.Profit < 0m;
}