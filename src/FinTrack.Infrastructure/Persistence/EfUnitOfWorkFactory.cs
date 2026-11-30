using FinTrack.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Infrastructure.Persistence;

public sealed class EfUnitOfWorkFactory : IUnitOfWorkFactory
{
    private readonly IDbContextFactory<FinTrackDbContext> _contextFactory;

    public EfUnitOfWorkFactory(IDbContextFactory<FinTrackDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public IUnitOfWork Create() => new EfUnitOfWork(_contextFactory.CreateDbContext());
}