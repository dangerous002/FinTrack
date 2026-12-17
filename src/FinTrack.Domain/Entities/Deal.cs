using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.Domain.Rules;

namespace FinTrack.Domain.Entities;

public class Deal : Entity
{
    public int PositionId { get; set; }
    public Position? Position { get; set; }

    public int AccountId { get; set; }
    public Account? Account { get; set; }

    public DateOnly Date { get; set; }
    public DealType Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }

    /// <summary>
    /// Правило 1 (количество и цена больше нуля) и допустимая дробность количества для типа инструмента.
    /// </summary>
    public void EnsureValid(InstrumentType instrumentType)
    {
        if (Quantity <= 0m)
            throw new BusinessRuleException("Количество должно быть больше нуля.");

        if (Price <= 0m)
            throw new BusinessRuleException("Цена должна быть больше нуля.");

        if (!InstrumentRules.IsValidQuantity(instrumentType, Quantity))
        {
            throw new BusinessRuleException(
                InstrumentRules.AllowsFractionalQuantity(instrumentType)
                    ? $"Количество может иметь не больше {InstrumentRules.MaxFractionDigits} знаков после запятой."
                    : "Для акций и облигаций количество должно быть целым.");
        }
    }
}