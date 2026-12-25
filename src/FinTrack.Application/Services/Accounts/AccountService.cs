using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Domain.Calculations;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Application.Services;

public sealed class AccountService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger) : IAccountService
{
    public async Task<IReadOnlyList<AccountBalanceDto>> GetBalancesAsync(bool includeArchived, CancellationToken cancellationToken = default)
    {
        using var unitOfWork = unitOfWorkFactory.Create();
        var accounts = await unitOfWork.Accounts.ListAsync(cancellationToken);

        // Одна выборка операций на все счета (раньше было по запросу на каждый счёт).
        var transactions = await unitOfWork.Transactions.ListAsync(cancellationToken);

        // Сделки по инвестициям тоже меняют остаток (правило 5).
        var deals = (await unitOfWork.Deals.ListAsync(cancellationToken)).ToLookup(d => d.AccountId);

        // Раскладываем операции по счетам, которых они касаются.
        // Перевод касается двух счетов: откуда и куда.
        var byAccount = new Dictionary<int, List<Transaction>>();
        foreach (var transaction in transactions)
        {
            AddTo(byAccount, transaction.AccountId, transaction);

            if (transaction.Type == TransactionType.Transfer
                && transaction.TargetAccountId is { } target
                && target != transaction.AccountId)
            {
                AddTo(byAccount, target, transaction);
            }
        }

        return accounts
            .Where(a => includeArchived || !a.IsArchived)
            .OrderBy(a => a.Type)
            .ThenBy(a => a.Name)
            .Select(account =>
            {
                var own = byAccount.TryGetValue(account.Id, out var list) ? list : [];
                return ToDto(account, BalanceCalculator.Calculate(account, own, deals[account.Id]));
            })
            .ToList();
    }

    public async Task<AccountBalanceDto> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request.Name, request.Type, request.InterestRate, request.TermMonths);

        var account = new Account
        {
            Name = request.Name.Trim(),
            Type = request.Type,
            InitialBalance = request.InitialBalance,
            InterestRate = request.InterestRate,
            TermMonths = request.TermMonths
        };

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            await unitOfWork.Accounts.AddAsync(account, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new AccountsChanged());
        return ToDto(account, account.InitialBalance);
    }

    public async Task UpdateAsync(UpdateAccountRequest request, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var account = await GetAccountAsync(unitOfWork, request.Id, cancellationToken);

            // Тип счёта не меняется, поэтому проверяем по текущему типу.
            Validate(request.Name, account.Type, request.InterestRate, request.TermMonths);

            account.Name = request.Name.Trim();
            account.InitialBalance = request.InitialBalance;
            account.InterestRate = request.InterestRate;
            account.TermMonths = request.TermMonths;

            unitOfWork.Accounts.Update(account);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new AccountsChanged());
    }

    public async Task ArchiveAsync(int id, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var account = await GetAccountAsync(unitOfWork, id, cancellationToken);

            account.IsArchived = true;

            unitOfWork.Accounts.Update(account);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new AccountsChanged());
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var account = await GetAccountAsync(unitOfWork, id, cancellationToken);

            // Правило 8: счёт с историей удалить нельзя, только архивировать.
            if (await unitOfWork.Accounts.HasHistoryAsync(id, cancellationToken))
            {
                throw new BusinessRuleException(
                    "По счёту есть операции или сделки, поэтому его нельзя удалить. Архивируйте счёт.");
            }

            unitOfWork.Accounts.Remove(account);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new AccountsChanged());
    }

    private static async Task<Account> GetAccountAsync(
        IUnitOfWork unitOfWork,
        int id,
        CancellationToken cancellationToken)
        => await unitOfWork.Accounts.GetByIdAsync(id, cancellationToken)
           ?? throw new NotFoundException("Счёт не найден.");

    private static void Validate(string name, AccountType type, decimal? interestRate, int? termMonths)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Введите название счёта.");

        if (type != AccountType.Deposit && (interestRate is not null || termMonths is not null))
            throw new BusinessRuleException("Ставка и срок задаются только для вклада.");

        if (interestRate is < 0)
            throw new BusinessRuleException("Ставка не может быть отрицательной.");

        if (termMonths is <= 0)
            throw new BusinessRuleException("Срок вклада должен быть больше нуля.");
    }

    private static void AddTo(Dictionary<int, List<Transaction>> byAccount, int accountId, Transaction transaction)
    {
        if (!byAccount.TryGetValue(accountId, out var list))
        {
            list = [];
            byAccount[accountId] = list;
        }

        list.Add(transaction);
    }

    private static AccountBalanceDto ToDto(Account account, decimal balance) => new(
        account.Id,
        account.Name,
        account.Type,
        account.InitialBalance,
        balance,
        account.InterestRate,
        account.TermMonths,
        account.IsArchived);
}