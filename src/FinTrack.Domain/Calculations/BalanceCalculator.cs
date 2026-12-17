using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;

namespace FinTrack.Domain.Calculations;

/// <summary>Остаток счёта (правило 5 ТЗ). Остаток не хранится, а вычисляется из операций и сделок.</summary>
public static class BalanceCalculator
{
    public static decimal Calculate(Account account, IEnumerable<Transaction> transactions)
    {
        var balance = account.InitialBalance;

        foreach (var transaction in transactions)
        {
            // Операция с этого счёта: доход приходит, расход и исходящий перевод уходят.
            if (transaction.AccountId == account.Id)
            {
                balance += transaction.Type switch
                {
                    TransactionType.Income => transaction.Amount,
                    TransactionType.Expense or TransactionType.Transfer => -transaction.Amount,
                    _ => 0m
                };
            }

            // Входящий перевод: деньги пришли на этот счёт с другого.
            if (transaction.Type == TransactionType.Transfer && transaction.TargetAccountId == account.Id)
            {
                balance += transaction.Amount;
            }
        }

        return balance;
    }

    /// <summary>Остаток на конец дня <paramref name="asOf"/>: учитываются операции не позже этой даты.</summary>
    public static decimal Calculate(Account account, IEnumerable<Transaction> transactions, DateOnly asOf)
        => Calculate(account, transactions.Where(t => t.Date <= asOf));

    /// <summary>Остаток с учётом сделок по инвестициям: покупка уменьшает остаток, продажа увеличивает.</summary>
    public static decimal Calculate(Account account, IEnumerable<Transaction> transactions, IEnumerable<Deal> deals)
    {
        var balance = Calculate(account, transactions);

        foreach (var deal in deals)
        {
            if (deal.AccountId != account.Id)
                continue;

            var amount = deal.Quantity * deal.Price;
            balance += deal.Type == DealType.Buy ? -amount : amount;
        }

        return balance;
    }

    /// <summary>Остаток со сделками на конец дня <paramref name="asOf"/>.</summary>
    public static decimal Calculate(
        Account account,
        IEnumerable<Transaction> transactions,
        IEnumerable<Deal> deals,
        DateOnly asOf)
        => Calculate(account, transactions.Where(t => t.Date <= asOf), deals.Where(d => d.Date <= asOf));
}