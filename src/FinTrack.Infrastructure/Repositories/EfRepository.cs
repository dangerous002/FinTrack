using FinTrack.Application.Abstractions;
using FinTrack.Domain.Entities;
using FinTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Infrastructure.Repositories;

public class EfRepository<T> : IRepository<T> where T : Entity
{
    protected EfRepository(FinTrackDbContext context)
    {
        Context = context;
    }

    protected FinTrackDbContext Context { get; }

    protected DbSet<T> Entities => Context.Set<T>();

    public async Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => await Entities.FindAsync(new object[] { id }, cancellationToken);

    public async Task<IReadOnlyList<T>> ListAsync(CancellationToken cancellationToken = default) => await Entities.AsNoTracking().ToListAsync(cancellationToken);

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default) => await Entities.AddAsync(entity, cancellationToken);

    public void Update(T entity) => Entities.Update(entity);

    public void Remove(T entity) => Entities.Remove(entity);
}