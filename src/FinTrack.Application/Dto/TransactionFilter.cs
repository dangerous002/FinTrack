using FinTrack.Domain.Enums; 

namespace FinTrack.Application.Dto;

/// <summary>Условия выборки операций. Пустое поле означает «без ограничения».</summary>
public record TransactionFilter(
    DateOnly? From = null,
    DateOnly? To = null,
    int? AccountId = null,
    int? CategoryId = null,
    TransactionType? Type = null,
    string? Text = null);
