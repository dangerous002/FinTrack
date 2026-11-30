using FinTrack.Application.Abstractions;
using FinTrack.Domain.Entities;

namespace FinTrack.UnitTests.Fakes;

public class InMemoryRepository<T> : IRepository<T> where T : Entity
{
    protected InMemoryRepository(List<T> items)
    {
        Items = items;
    }

    protected List<T> Items { get; }

    public Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => Task.FromResult<T?>(Items.FirstOrDefault(x => x.Id == id));

    public Task<IReadOnlyList<T>> ListAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<T>>(Items.ToList());

    public Task AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        if (entity.Id == 0)
            entity.Id = Items.Count == 0 ? 1 : Items.Max(x => x.Id) + 1;

        Items.Add(entity);
        return Task.CompletedTask;
    }

    /// <summary>Объекты хранятся по ссылке, поэтому изменения уже видны в списке.</summary>
    public void Update(T entity)
    {
    }

    public void Remove(T entity) => Items.Remove(entity);
}