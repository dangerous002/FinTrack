using FinTrack.Domain.Enums;

namespace FinTrack.Application.Dto;

/// <summary>Операция для показа в списке: названия счетов и категории уже подставлены.</summary>
public sealed record TransactionDto(
    int Id,
    DateOnly Date,
    decimal Amount,
    TransactionType Type,
    int AccountId,
    string AccountName,
    int? TargetAccountId,
    string? TargetAccountName,
    int? CategoryId,
    string? CategoryName,
    string? CategoryColor,
    string? Note);

public sealed record CreateTransactionRequest(
    DateOnly Date,
    decimal Amount,
    TransactionType Type,
    int AccountId,
    int? TargetAccountId,
    int? CategoryId,
    string? Note);

public sealed record UpdateTransactionRequest(
    int Id,
    DateOnly Date,
    decimal Amount,
    TransactionType Type,
    int AccountId,
    int? TargetAccountId,
    int? CategoryId,
    string? Note);