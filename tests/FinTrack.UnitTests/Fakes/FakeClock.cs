using FinTrack.Application.Abstractions;

namespace FinTrack.UnitTests.Fakes;

public sealed class FakeClock : IClock
{
    public FakeClock(DateTime now)
    {
        Now = now;
    }

    public FakeClock(DateOnly today) : this(today.ToDateTime(TimeOnly.MinValue))
    {
    }

    public DateTime Now { get; set; }

    public DateOnly Today => DateOnly.FromDateTime(Now);

    public void Advance(TimeSpan span) => Now += span;
}