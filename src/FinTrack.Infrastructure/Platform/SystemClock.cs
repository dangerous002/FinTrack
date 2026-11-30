using FinTrack.Application.Abstractions;

namespace FinTrack.Infrastructure.Platform;

/// <summary>Единственное место в проекте, где используется <see cref="DateTime.Now"/>.</summary>
public sealed class SystemClock : IClock
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public DateTime Now => DateTime.Now;
}