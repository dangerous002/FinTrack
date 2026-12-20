using FinTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinTrack.Infrastructure.Seed;

/// <summary>Применяет миграции и создаёт категории по умолчанию при первом запуске.</summary>
public class DbInitializer
{
    private readonly IDbContextFactory<FinTrackDbContext> _contextFactory;

    public DbInitializer(IDbContextFactory<FinTrackDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            await context.Database.MigrateAsync(cancellationToken);

            if (!await context.Categories.AnyAsync(cancellationToken))
            {
                context.Categories.AddRange(DefaultCategories.Create());
                await context.SaveChangesAsync(cancellationToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw DatabaseErrors.Translate(ex);
        }
    }
}