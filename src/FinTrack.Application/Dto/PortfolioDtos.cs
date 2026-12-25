using FinTrack.Domain.Enums;

namespace FinTrack.Application.Dto;

public sealed record CreatePortfolioRequest(
    string Name);

public sealed record UpdatePortfolioRequest(
    int Id, 
    string Name);

public sealed record CreatePositionRequest(
    int PortfolioId,
    string Name,
    InstrumentType InstrumentType,
    decimal CurrentPrice);

/// <summary>Тип инструмента после создания не меняется, цена вводится отдельно.</summary>
public sealed record UpdatePositionRequest(
    int Id, 
    string Name);

public sealed record PositionSummary(
    int Id,
    int PortfolioId,
    string Name,
    InstrumentType InstrumentType,
    decimal Quantity,
    decimal AveragePrice,
    decimal Invested,
    decimal CurrentPrice,
    decimal Value,
    decimal Profit,
    decimal? ProfitPercent,
    bool IsArchived);

public sealed record PortfolioSummary(
    int Id,
    string Name,
    decimal Invested,
    decimal Value,
    decimal Profit,
    decimal? ProfitPercent,
    bool IsArchived,
    IReadOnlyList<PositionSummary> Positions);