using CommunityToolkit.Mvvm.Messaging;
using FinTrack.Application.Dto;
using FinTrack.Application.Messages;
using FinTrack.Application.Services;
using FinTrack.Domain.Entities;
using FinTrack.Domain.Enums;
using FinTrack.Domain.Exceptions;
using FinTrack.UnitTests.Fakes;

namespace FinTrack.UnitTests.Services;

public class TransactionServiceBulkTests
{
    private readonly FakeUnitOfWorkFactory _factory = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly TransactionService _service;
    private int _changedMessages;

    public TransactionServiceBulkTests()
    {
        _factory.Data.Accounts.Add(new Account { Id = 1, Name = "Карта", Type = AccountType.Debit });
        _factory.Data.Categories.Add(new Category
        {
            Id = 10,
            Name = "Питание",
            Kind = CategoryKind.Expense,
            Color = "#2F5FD0"
        });
        _messenger.Register<TransactionsChanged>(this, (_, _) => _changedMessages++);
        _service = new TransactionService(_factory, _messenger);
    }

    [Fact]
    public async Task CreateMany_SavesAllOperationsAndSendsOneMessage()
    {
        var created = await _service.CreateManyAsync([Expense(100m), Expense(200m), Expense(300m)]);

        Assert.Equal(3, created);
        Assert.Equal(3, _factory.Data.Transactions.Count);
        Assert.Equal(1, _changedMessages);
    }

    [Fact]
    public async Task CreateMany_OneInvalidOperation_SavesNothingAndSendsNothing()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.CreateManyAsync([Expense(100m), Expense(0m), Expense(300m)]));

        Assert.Empty(_factory.Data.Transactions);
        Assert.Equal(0, _changedMessages);
    }

    [Fact]
    public async Task CreateMany_EmptyList_DoesNothing()
    {
        var created = await _service.CreateManyAsync([]);

        Assert.Equal(0, created);
        Assert.Equal(0, _changedMessages);
    }

    [Fact]
    public async Task CreateMany_SaveFails_SendsNoMessage()
    {
        _factory.FailOnSave = true;

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CreateManyAsync([Expense(100m)]));

        Assert.Equal(0, _changedMessages);
    }

    private static CreateTransactionRequest Expense(decimal amount)
        => new(new DateOnly(2026, 11, 5), amount, TransactionType.Expense, 1, null, 10, "Кофе");
}