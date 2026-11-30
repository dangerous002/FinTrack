using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FinTrack.Infrastructure.Persistence;

/// <summary>Нужна только инструменту <c>dotnet ef</c> при создании миграций.</summary>
public class FinTrackDbContextFactory : IDesignTimeDbContextFactory<FinTrackDbContext>
{
    public FinTrackDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<FinTrackDbContext>()
            .UseSqlite("Data Source=fintrack-design.db")
            .Options;

        return new FinTrackDbContext(options);
    }
}