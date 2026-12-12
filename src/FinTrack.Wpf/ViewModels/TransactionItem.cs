using Fintrack.Application.Dto;
using FinTrack.Application.Dto;
using FinTrack.Domain.Enums;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Строка таблицы операций: операция и подписи, нужные только для показа.</summary>
public sealed record TransactionItem(TransactionDto Transaction)
{
    public bool IsIncome => Transaction.Type == TransactionType.Income;

    public bool IsExpense => Transaction.Type == TransactionType.Expense;

    public bool IsTransfer => Transaction.Type == TransactionType.Transfer;

    /// <summary>У перевода — «Откуда → Куда».</summary>
    public string AccountText => IsTransfer
        ? $"{Transaction.AccountName} → {Transaction.TargetAccountName}"
        : Transaction.AccountName;
}