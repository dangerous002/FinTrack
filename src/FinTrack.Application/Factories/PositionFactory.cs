using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;

namespace FinTrack.Application.Factories;

/// <summary>Единственное место, где создаётся позиция: проверяет вход и заполняет поля.</summary>
public static class PositionFactory
{
    public static Position Create(int portfolioId, string name, InstrumentType instrumentType, decimal currentPrice)
        => throw new NotImplementedException();
}