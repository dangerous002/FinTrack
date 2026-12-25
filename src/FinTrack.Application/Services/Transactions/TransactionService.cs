using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Abstractions;
using FinTrack.Application.Messages;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;

namespace FinTrack.Application.Services;

public sealed class TransactionService(IUnitOfWorkFactory unitOfWorkFactory, IMessenger messenger) : ITransactionService
{
    public async Task<IReadOnlyList<TransactionDto>> QueryAsync(TransactionFilter filter, CancellationToken cancellationToken = default)
    {
        using var unitOfWork = unitOfWorkFactory.Create();

        var transactions = await unitOfWork.Transactions.QueryAsync(filter, cancellationToken);
        var lookup = await LoadLookupAsync(unitOfWork, cancellationToken);

        return transactions
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .Select(t => ToDto(t, lookup))
            .ToList();
    }

    public async Task<TransactionDto> CreateAsync(CreateTransactionRequest request, CancellationToken cancellationToken = default)
    {
        var transaction = ToNewTransaction(request);

        TransactionDto dto;
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var lookup = await LoadLookupAsync(unitOfWork, cancellationToken);
            Validate(transaction, lookup, existing: null);

            await unitOfWork.Transactions.AddAsync(transaction, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            dto = ToDto(transaction, lookup);
        }

        messenger.Send(new TransactionsChanged());
        return dto;
    }

    public async Task<int> CreateManyAsync(IReadOnlyList<CreateTransactionRequest> requests, CancellationToken cancellationToken = default)
    {
        if (requests.Count == 0)
            return 0;

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            // Счета и категории читаем один раз на весь пакет.
            var lookup = await LoadLookupAsync(unitOfWork, cancellationToken);

            foreach (var request in requests)
            {
                var transaction = ToNewTransaction(request);
                Validate(transaction, lookup, existing: null);
                await unitOfWork.Transactions.AddAsync(transaction, cancellationToken);
            }

            // Одно сохранение = одна транзакция в базе: все операции или ни одной.
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new TransactionsChanged());
        return requests.Count;
    }

    public async Task UpdateAsync(UpdateTransactionRequest request, CancellationToken cancellationToken = default)
    {
        // «Кандидат»: новые значения проверяются до того, как тронуть сохранённую операцию.
        var candidate = new Transaction
        {
            Id = request.Id,
            Date = request.Date,
            Amount = request.Amount,
            Type = request.Type,
            AccountId = request.AccountId,
            TargetAccountId = request.TargetAccountId,
            CategoryId = request.CategoryId,
            Note = NormalizeNote(request.Note)
        };

        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var existing = await unitOfWork.Transactions.GetByIdAsync(request.Id, cancellationToken)
                           ?? throw new NotFoundException("Операция не найдена.");

            var lookup = await LoadLookupAsync(unitOfWork, cancellationToken);
            Validate(candidate, lookup, existing);

            existing.Date = candidate.Date;
            existing.Amount = candidate.Amount;
            existing.Type = candidate.Type;
            existing.AccountId = candidate.AccountId;
            existing.TargetAccountId = candidate.TargetAccountId;
            existing.CategoryId = candidate.CategoryId;
            existing.Note = candidate.Note;

            unitOfWork.Transactions.Update(existing);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new TransactionsChanged());
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        using (var unitOfWork = unitOfWorkFactory.Create())
        {
            var transaction = await unitOfWork.Transactions.GetByIdAsync(id, cancellationToken)
                              ?? throw new NotFoundException("Операция не найдена.");

            unitOfWork.Transactions.Remove(transaction);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        messenger.Send(new TransactionsChanged());
    }

    /// <summary>Все правила 1–4 для одной операции. <paramref name="existing"/> — её сохранённая версия при изменении.</summary>
    private static void Validate(Transaction transaction, Lookup lookup, Transaction? existing)
    {
        // Правила 1 и 4: проверяются по самой операции.
        transaction.EnsureValid();

        var account = lookup.Accounts.GetValueOrDefault(transaction.AccountId)
                      ?? throw new NotFoundException("Счёт не найден.");

        if (account.IsArchived && existing?.AccountId != transaction.AccountId)
        {
            throw new BusinessRuleException("Нельзя добавить операцию на архивный счёт.");
        }

        if (transaction.TargetAccountId is { } targetId)
        {
            var target = lookup.Accounts.GetValueOrDefault(targetId)
                         ?? throw new NotFoundException("Счёт назначения не найден.");

            if (target.IsArchived && existing?.TargetAccountId != targetId)
                throw new BusinessRuleException("Нельзя перевести деньги на архивный счёт.");
        }

        if (transaction.Type != TransactionType.Transfer)
        {
            // Правило 3: доходы и расходы — только по дебетовым счетам.
            if (account.Type != AccountType.Debit)
                throw new BusinessRuleException("Доходы и расходы можно записывать только по дебетовым счетам. Для других счетов используйте перевод.");
        }

        if (transaction.CategoryId is { } categoryId)
        {
            var category = lookup.Categories.GetValueOrDefault(categoryId)
                           ?? throw new NotFoundException("Категория не найдена.");

            if (category.IsArchived && existing?.CategoryId != categoryId)
                throw new BusinessRuleException("Нельзя выбрать архивную категорию.");

            // Правило 2: вид категории совпадает с типом операции.
            var expectedKind = transaction.Type == TransactionType.Income
                ? CategoryKind.Income
                : CategoryKind.Expense;

            if (category.Kind != expectedKind)
                throw new BusinessRuleException(transaction.Type == TransactionType.Income ? "Для дохода нужна категория дохода." : "Для расхода нужна категория расхода.");
        }
    }

    private static Transaction ToNewTransaction(CreateTransactionRequest request) => new()
    {
        Date = request.Date,
        Amount = request.Amount,
        Type = request.Type,
        AccountId = request.AccountId,
        TargetAccountId = request.TargetAccountId,
        CategoryId = request.CategoryId,
        Note = NormalizeNote(request.Note)
    };

    private static async Task<Lookup> LoadLookupAsync(IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        var accounts = await unitOfWork.Accounts.ListAsync(cancellationToken);
        var categories = await unitOfWork.Categories.ListAsync(cancellationToken);

        return new Lookup(
            accounts.ToDictionary(a => a.Id),
            categories.ToDictionary(c => c.Id));
    }

    private static string? NormalizeNote(string? note)
        => string.IsNullOrWhiteSpace(note) ? null : note.Trim();

    private static TransactionDto ToDto(Transaction t, Lookup lookup)
    {
        var account = lookup.Accounts.GetValueOrDefault(t.AccountId);
        var target = t.TargetAccountId is { } targetId ? lookup.Accounts.GetValueOrDefault(targetId) : null;
        var category = t.CategoryId is { } categoryId ? lookup.Categories.GetValueOrDefault(categoryId) : null;

        return new TransactionDto(
            t.Id,
            t.Date,
            t.Amount,
            t.Type,
            t.AccountId,
            account?.Name ?? string.Empty,
            t.TargetAccountId,
            target?.Name,
            t.CategoryId,
            CategoryName(category, lookup),
            category?.Color,
            t.Note);
    }

    /// <summary>Для подкатегории — «Родитель · Подкатегория» (docs/design.md).</summary>
    private static string? CategoryName(Category? category, Lookup lookup)
    {
        if (category is null)
            return null;

        return category.ParentId is { } parentId && lookup.Categories.TryGetValue(parentId, out var parent)
            ? $"{parent.Name} · {category.Name}"
            : category.Name;
    }

    private sealed record Lookup(
        Dictionary<int, Account> Accounts,
        Dictionary<int, Category> Categories);
}