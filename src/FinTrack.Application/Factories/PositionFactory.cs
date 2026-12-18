using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Application.Factories;

/// <summary>Единственное место, где создаётся позиция: проверяет вход и заполняет поля.</summary>
public static class PositionFactory
{
    public static Position Create(int portfolioId, string name, InstrumentType instrumentType, decimal currentPrice)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Введите название позиции.");

        if (!Enum.IsDefined(instrumentType))
            throw new BusinessRuleException("Выберите тип инструмента.");

        if (currentPrice <= 0m)
            throw new BusinessRuleException("Цена должна быть больше нуля.");

        return new Position
        {
            PortfolioId = portfolioId,
            Name = name.Trim(),
            InstrumentType = instrumentType,
            CurrentPrice = currentPrice
        };
    }
}