using FinTrack.Application.Abstractions;

namespace FinTrack.UnitTests.Fakes;

/// <summary>
/// Хранит «зафиксированные» данные. Каждый <see cref="Create"/> работает с копией,
/// которая попадает в данные только после успешного <c>SaveChangesAsync</c>.
/// </summary>
public sealed class FakeUnitOfWorkFactory : IUnitOfWorkFactory
{
    /// <summary>Зафиксированные данные. В тесте их заполняют до вызова <see cref="Create"/>.</summary>
    public FakeData Data { get; private set; } = new();

    /// <summary>Если true, сохранение завершается ошибкой и изменения не фиксируются.</summary>
    public bool FailOnSave { get; set; }

    public IUnitOfWork Create() => new FakeUnitOfWork(this, Data.Clone());

    internal void Commit(FakeData working) => Data = working.Clone();
}