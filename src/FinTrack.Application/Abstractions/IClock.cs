namespace FinTrack.Application.Abstractions;

public interface IClock
{
    DateOnly Today { get; }
    DateTime Now { get; }
}