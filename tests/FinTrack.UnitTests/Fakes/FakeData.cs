using FinTrack.Domain.Entities;

namespace FinTrack.UnitTests.Fakes;

/// <summary>Содержимое «базы данных» для тестов: по одному списку на каждую сущность.</summary>
public class FakeData
{
    public List<Account> Accounts { get; private init; } = [];
    public List<Category> Categories { get; private init; } = [];
    public List<Transaction> Transactions { get; private init; } = [];
    public List<Portfolio> Portfolios { get; private init; } = [];
    public List<Position> Positions { get; private init; } = [];
    public List<Deal> Deals { get; private init; } = [];
    public List<Goal> Goals { get; private init; } = [];
    public List<Asset> Assets { get; private init; } = [];

    /// <summary>Копия списков. Сами объекты сущностей не копируются.</summary>
    public FakeData Clone() => new()
    {
        Accounts = [.. Accounts],
        Categories = [.. Categories],
        Transactions = [.. Transactions],
        Portfolios = [.. Portfolios],
        Positions = [.. Positions],
        Deals = [.. Deals],
        Goals = [.. Goals],
        Assets = [.. Assets]
    };
}