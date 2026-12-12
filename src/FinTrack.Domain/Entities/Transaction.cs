using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Domain.Entities;

public class Transaction : Entity
{
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }

    public int AccountId { get; set; }
    public Account? Account { get; set; }

    /// <summary>Только для перевода.</summary>
    public int? TargetAccountId { get; set; }
    public Account? TargetAccount { get; set; }

    /// <summary>Только для дохода и расхода.</summary>
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    public string? Note { get; set; }

    /// <summary>Проверяет правила, видимые по самой операции (правила 1 и 4 ТЗ).</summary>
    public void EnsureValid()
    {
        // Правило 1: сумма больше нуля.
        if (Amount <= 0)
        {
            throw new BusinessRuleException("Сумма операции должна быть больше нуля.");
        }

        if (Type == TransactionType.Transfer)
        {
            // Правило 4: у перевода два разных счёта и нет категории.
            if (TargetAccountId is null)
                throw new BusinessRuleException("Укажите счёт, на который переводятся деньги.");

            if (TargetAccountId == AccountId)
                throw new BusinessRuleException("Счета перевода должны быть разными.");

            if (CategoryId is not null)
                throw new BusinessRuleException("У перевода не бывает категории.");
        }
        else
        {
            if (CategoryId is null)
                throw new BusinessRuleException("Выберите категорию операции.");

            if (TargetAccountId is not null)
                throw new BusinessRuleException("Счёт назначения указывается только у перевода.");
        }
    }
}