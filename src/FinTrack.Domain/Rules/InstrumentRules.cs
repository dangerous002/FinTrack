using FinTrack.Domain.Enums;

namespace FinTrack.Domain.Rules;

/// <summary>Правила количества по типу инструмента (решение 7 из плана недели 5).</summary>
public static class InstrumentRules
{
    /// <summary>Сколько знаков после запятой допустимо в количестве криптовалюты и металлов.</summary>
    public const int MaxFractionDigits = 8;

    public static bool AllowsFractionalQuantity(InstrumentType type)
        => type is InstrumentType.Crypto or InstrumentType.PreciousMetal;

    public static bool IsValidQuantity(InstrumentType type, decimal quantity)
        => throw new NotImplementedException();
}