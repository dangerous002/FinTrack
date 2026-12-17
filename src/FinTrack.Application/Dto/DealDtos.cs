using FinTrack.Domain.Enums;

namespace FinTrack.Application.Dto;

public sealed record CreateDealRequest(
    int PositionId,
    int AccountId,
    DateOnly Date,
    DealType Type,
    decimal Quantity,
    decimal Price);

public sealed record DealDto(
    int Id,
    int PositionId,
    int AccountId,
    string AccountName,
    DateOnly Date,
    DealType Type,
    decimal Quantity,
    decimal Price)
{
    /// <summary>Сумма сделки: количество × цена.</summary>
    public decimal Amount => Quantity * Price;
}