using FinTrack.Application.Abstractions;

namespace FinTrack.UnitTests.Fakes;

public sealed class FixedClock(DateOnly today) : IClock
{
    public FixedClock() : this(new DateOnly(2026, 11, 20))
    {
    }

    public DateOnly Today { get; } = today;

    public DateTime Now => Today.ToDateTime(new TimeOnly(12, 0));
}